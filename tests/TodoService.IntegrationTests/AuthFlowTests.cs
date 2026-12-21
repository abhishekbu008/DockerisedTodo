using System.Text;
using System.Text.Json;
using TodoService.IntegrationTests.Support;
using Xunit;

namespace TodoService.IntegrationTests;

/// <summary>
/// Authentication/authorization against a REAL Keycloak container (realm imported from
/// deploy/keycloak/todo-realm.json): password-grant tokens, role policies (user/admin),
/// azp audience validation and 401/403 behavior.
/// </summary>
[Collection(IntegrationCollection.Name)]
public sealed class AuthFlowTests
{
    private readonly HttpClient _api;
    private readonly string _keycloakIssuer;

    public AuthFlowTests(IntegrationFixture fixture)
    {
        _keycloakIssuer = fixture.KeycloakIssuer;

        var factory = fixture.CreateApiFactory(nameof(AuthFlowTests), _keycloakIssuer);
        _api = factory.CreateClient();
    }

    [Fact]
    public async Task UserToken_CanCreateAndReadTodos()
    {
        var token = await GetTokenAsync("todo-user", "todo-user-password");

        var create = await SendAsync(
            HttpMethod.Post,
            "/api/todos",
            token,
            TodoApiTests.JsonContent(new { title = "created via real keycloak token" }));
        Assert.Equal(System.Net.HttpStatusCode.Created, create.StatusCode);

        var read = await SendAsync(HttpMethod.Get, "/api/todos", token);
        Assert.Equal(System.Net.HttpStatusCode.OK, read.StatusCode);
    }

    [Fact]
    public async Task UserToken_CannotDeleteTodos()
    {
        var token = await GetTokenAsync("todo-user", "todo-user-password");

        var delete = await SendAsync(HttpMethod.Delete, $"/api/todos/{Guid.NewGuid()}", token);
        Assert.Equal(System.Net.HttpStatusCode.Forbidden, delete.StatusCode);
    }

    [Fact]
    public async Task AdminToken_CanCreateAndDeleteTodos()
    {
        var token = await GetTokenAsync("todo-admin", "todo-admin-password");

        var create = await SendAsync(
            HttpMethod.Post,
            "/api/todos",
            token,
            TodoApiTests.JsonContent(new { title = "to be deleted" }));
        Assert.Equal(System.Net.HttpStatusCode.Created, create.StatusCode);

        using var json = JsonDocument.Parse(await create.Content.ReadAsStringAsync());
        var id = json.RootElement.GetProperty("id").GetGuid();

        var delete = await SendAsync(HttpMethod.Delete, $"/api/todos/{id}", token);
        Assert.Equal(System.Net.HttpStatusCode.NoContent, delete.StatusCode);
    }

    [Fact]
    public async Task Request_WithoutToken_Returns401()
    {
        var response = await SendAsync(HttpMethod.Get, "/api/todos", token: null);
        Assert.Equal(System.Net.HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Request_WithInvalidToken_Returns401()
    {
        var response = await SendAsync(HttpMethod.Get, "/api/todos", "not-a-real-jwt");
        Assert.Equal(System.Net.HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task AccessToken_ContainsExpectedClaims()
    {
        var token = await GetTokenAsync("todo-admin", "todo-admin-password");
        var payload = DecodeJwtPayload(token);

        // Audience is carried in "azp" (Keycloak does not emit "aud" for API clients).
        Assert.Equal("todo-api", payload.GetProperty("azp").GetString());
        Assert.Equal("Bearer", payload.GetProperty("typ").GetString());
        Assert.Equal("todo-admin", payload.GetProperty("preferred_username").GetString());
        Assert.Equal(_keycloakIssuer, payload.GetProperty("iss").GetString());

        var realmRoles = payload.GetProperty("realm_access").GetProperty("roles")
            .EnumerateArray()
            .Select(role => role.GetString())
            .ToArray();
        Assert.Contains("user", realmRoles);
        Assert.Contains("admin", realmRoles);

        // Client roles are emitted per client under resource_access (todo-manager is
        // assigned to todo-admin in deploy/keycloak/todo-realm.json).
        var clientRoles = payload.GetProperty("resource_access")
            .GetProperty("todo-api")
            .GetProperty("roles")
            .EnumerateArray()
            .Select(role => role.GetString())
            .ToArray();
        Assert.Contains("todo-manager", clientRoles);
    }

    /// <summary>Decodes the JWT payload segment without signature verification (test-only).</summary>
    private static JsonElement DecodeJwtPayload(string jwt)
    {
        var segments = jwt.Split('.');
        Assert.Equal(3, segments.Length);

        var payload = segments[1];
        switch (payload.Length % 4)
        {
            case 2:
                payload += "==";
                break;
            case 3:
                payload += "=";
                break;
        }

        var bytes = Convert.FromBase64String(payload.Replace('-', '+').Replace('_', '/'));
        using var document = JsonDocument.Parse(Encoding.UTF8.GetString(bytes));
        return document.RootElement.Clone();
    }

    private async Task<HttpResponseMessage> SendAsync(
        HttpMethod method,
        string path,
        string? token,
        HttpContent? content = null)
    {
        using var request = new HttpRequestMessage(method, path);

        if (token is not null)
        {
            request.Headers.Authorization =
                new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
        }

        if (content is not null)
        {
            request.Content = content;
        }

        return await _api.SendAsync(request);
    }

    private async Task<string> GetTokenAsync(string username, string password)
    {
        using var http = new HttpClient();
        using var response = await http.PostAsync(
            $"{_keycloakIssuer}/protocol/openid-connect/token",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["grant_type"] = "password",
                ["client_id"] = "todo-api",
                ["username"] = username,
                ["password"] = password,
            }));

        response.EnsureSuccessStatusCode();

        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return json.RootElement.GetProperty("access_token").GetString()
            ?? throw new InvalidOperationException("Keycloak did not return an access_token.");
    }
}
using System.Net;
using System.Text;
using System.Text.Json;
using TodoService.IntegrationTests.Support;
using Xunit;

namespace TodoService.IntegrationTests;

/// <summary>
/// End-to-end HTTP tests for the Todo API against a real SQL Server (Testcontainers),
/// authenticated with the test auth handler. Covers CRUD, status codes and validation
/// problems; pagination/authorization/health coverage is in the companion partial file.
/// </summary>
[Collection(IntegrationCollection.Name)]
public sealed partial class TodoApiTests
{
    private readonly HttpClient _user;
    private readonly HttpClient _admin;
    private readonly HttpClient _anonymous;

    public TodoApiTests(IntegrationFixture fixture)
    {
        var factory = fixture.CreateApiFactory(nameof(TodoApiTests));

        _user = factory.CreateClient();
        _user.DefaultRequestHeaders.Add(TestAuthHandler.RoleHeader, "user");

        _admin = factory.CreateClient();
        _admin.DefaultRequestHeaders.Add(TestAuthHandler.RoleHeader, "admin");

        _anonymous = factory.CreateClient();
    }

    [Fact]
    public async Task CreateTodo_ValidRequest_Returns201WithLocation()
    {
        var response = await _user.PostAsync("/api/todos", JsonContent(new { title = "write integration tests", description = "verify the full stack" }));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.NotNull(response.Headers.Location);

        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("write integration tests", json.RootElement.GetProperty("title").GetString());
        Assert.False(json.RootElement.GetProperty("isCompleted").GetBoolean());
        Assert.NotEqual(Guid.Empty, json.RootElement.GetProperty("id").GetGuid());
    }

    [Fact]
    public async Task CreateTodo_EmptyTitle_Returns400ValidationProblem()
    {
        var response = await _user.PostAsync("/api/todos", JsonContent(new { title = "" }));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.True(json.RootElement.TryGetProperty("errors", out var errors));
        Assert.True(errors.TryGetProperty("title", out _));
    }

    [Fact]
    public async Task GetTodoById_UnknownId_Returns404ProblemJson()
    {
        var response = await _user.GetAsync($"/api/todos/{Guid.NewGuid()}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);

        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("Todo not found", json.RootElement.GetProperty("title").GetString());
        Assert.Equal(404, json.RootElement.GetProperty("status").GetInt32());
    }

    [Fact]
    public async Task UpdateTodo_ChangesTitleAndDescription()
    {
        using var created = await CreateTodoAsync("original title");
        var id = created.RootElement.GetProperty("id").GetGuid();

        var response = await _user.PutAsync(
            $"/api/todos/{id}",
            JsonContent(new { title = "updated title", description = "updated description" }));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("updated title", json.RootElement.GetProperty("title").GetString());
        Assert.Equal("updated description", json.RootElement.GetProperty("description").GetString());
    }

    [Fact]
    public async Task CompleteTodo_MarksTodoCompleted()
    {
        using var created = await CreateTodoAsync("complete me");
        var id = created.RootElement.GetProperty("id").GetGuid();

        var patch = await _user.PatchAsync($"/api/todos/{id}/complete", null);
        Assert.Equal(HttpStatusCode.NoContent, patch.StatusCode);

        var get = await _user.GetAsync($"/api/todos/{id}");
        Assert.Equal(HttpStatusCode.OK, get.StatusCode);

        using var json = JsonDocument.Parse(await get.Content.ReadAsStringAsync());
        Assert.True(json.RootElement.GetProperty("isCompleted").GetBoolean());
    }

    internal static StringContent JsonContent(object payload) =>
        new(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");

    internal async Task<JsonDocument> CreateTodoAsync(string title)
    {
        var response = await _user.PostAsync("/api/todos", JsonContent(new { title }));
        response.EnsureSuccessStatusCode();
        return JsonDocument.Parse(await response.Content.ReadAsStringAsync());
    }
}
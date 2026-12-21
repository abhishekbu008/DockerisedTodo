using System.Text.Json;
using Testcontainers.Keycloak;
using Testcontainers.MsSql;
using Xunit;

namespace TodoService.IntegrationTests.Support;

/// <summary>
/// Shared per-collection infrastructure: one SQL Server and one Keycloak container
/// for all integration tests. Each test class gets its own database so tests cannot
/// see each other's rows (EF migrations run per factory startup and create the
/// database on first use).
/// </summary>
public sealed class IntegrationFixture : IAsyncLifetime
{
    /// <summary>Meets SQL Server password complexity requirements. Test-only credential.</summary>
    public const string SaPassword = "YourStrong(!)Password";

    private MsSqlContainer? _sqlServer;
    private KeycloakContainer? _keycloak;

    /// <summary>
    /// Issuer discovered from the running Keycloak container's OIDC discovery document —
    /// guaranteed to match the "iss" claim of tokens issued by this container.
    /// </summary>
    public string KeycloakIssuer { get; private set; } = string.Empty;

    public async Task InitializeAsync()
    {
        _sqlServer = new MsSqlBuilder("mcr.microsoft.com/mssql/server:2022-latest")
            .WithPassword(SaPassword)
            .Build();

        // Realm import matches the Docker Compose setup (same deploy/keycloak/todo-realm.json).
        _keycloak = new KeycloakBuilder("keycloak/keycloak:26.8.4")
            .WithRealm(Path.Combine(AppContext.BaseDirectory, "todo-realm.json"))
            .Build();

        // Start both in parallel; each container's wait strategy blocks until ready.
        await Task.WhenAll(_sqlServer.StartAsync(), _keycloak.StartAsync());

        KeycloakIssuer = await DiscoverIssuerAsync(_keycloak);
    }

    public async Task DisposeAsync()
    {
        if (_sqlServer is not null)
        {
            await _sqlServer.DisposeAsync();
            _sqlServer = null;
        }

        if (_keycloak is not null)
        {
            await _keycloak.DisposeAsync();
            _keycloak = null;
        }
    }

    private static async Task<string> DiscoverIssuerAsync(KeycloakContainer keycloak)
    {
        // GetBaseAddress() may carry a trailing slash; Keycloak rejects non-normalized
        // paths ("//realms/...") with 400 "missingNormalization".
        var discoveryUrl =
            $"{keycloak.GetBaseAddress().TrimEnd('/')}/realms/todo/.well-known/openid-configuration";

        using var http = new HttpClient();
        using var response = await http.GetAsync(discoveryUrl);
        var body = await response.Content.ReadAsStringAsync();

        if (!response.IsSuccessStatusCode)
        {
            throw new InvalidOperationException(
                $"OIDC discovery failed at {discoveryUrl}: " +
                $"{(int)response.StatusCode} {response.ReasonPhrase}. Body: {body}");
        }

        using var document = JsonDocument.Parse(body);
        return document.RootElement.GetProperty("issuer").GetString()
            ?? throw new InvalidOperationException("OIDC discovery did not return an issuer.");
    }

    public string CreateDatabaseConnectionString(string database)
    {
        var sqlServer = _sqlServer ?? throw new InvalidOperationException("Fixture is not initialized.");

        return string.Join(';',
            $"Server={sqlServer.Hostname},{sqlServer.GetMappedPublicPort(1433)}",
            $"Database={database}",
            "User Id=sa",
            $"Password={SaPassword}",
            "TrustServerCertificate=True",
            "Encrypt=False");
    }

    public TodoApiFactory CreateApiFactory(string database, string? keycloakAuthority = null) =>
        new(CreateDatabaseConnectionString(database), keycloakAuthority);
}

[CollectionDefinition(IntegrationCollection.Name)]
public sealed class IntegrationCollection : ICollectionFixture<IntegrationFixture>
{
    public const string Name = "Integration";
}
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace TodoService.IntegrationTests.Support;

/// <summary>
/// Hosts the real API (Program) in-memory against a Testcontainers SQL Server.
/// Two modes:
///  - keycloakAuthority == null: the JWT handler is replaced by <see cref="TestAuthHandler"/>
///    (roles via the X-Test-Role header) — endpoint/CRUD tests.
///  - keycloakAuthority != null: real Keycloak JWT validation stays in place — auth flow tests.
/// </summary>
public sealed class TodoApiFactory : WebApplicationFactory<Program>
{
    private readonly string _connectionString;
    private readonly string? _keycloakAuthority;

    public TodoApiFactory(string connectionString, string? keycloakAuthority = null)
    {
        _connectionString = connectionString;
        _keycloakAuthority = keycloakAuthority;
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");

        builder.UseSetting("ConnectionStrings:DefaultConnection", _connectionString);
        builder.UseSetting("Database:MigrateOnStartup", "true");

        // Startup validation requires Keycloak settings even in test mode.
        builder.UseSetting("Keycloak:Audience", "todo-api");
        builder.UseSetting("Keycloak:RequireHttpsMetadata", "false");

        if (_keycloakAuthority is not null)
        {
            // The authority/issuer must match what the real Keycloak container puts in tokens.
            builder.UseSetting("Keycloak:Authority", _keycloakAuthority);
            builder.UseSetting("Keycloak:Issuers:0", _keycloakAuthority);
        }
        else
        {
            // Placeholder values satisfy startup validation; JwtBearer is never exercised.
            builder.UseSetting("Keycloak:Authority", "http://localhost:1/realms/test");
        }

        builder.ConfigureTestServices(services =>
        {
            if (_keycloakAuthority is null)
            {
                services
                    .AddAuthentication(TestAuthHandler.AuthenticationScheme)
                    .AddScheme<AuthenticationSchemeOptions, TestAuthHandler>(
                        TestAuthHandler.AuthenticationScheme,
                        _ => { });

                // Make the test scheme the default (JwtBearer stays registered but unused).
                services.PostConfigure<AuthenticationOptions>(options =>
                {
                    options.DefaultScheme = TestAuthHandler.AuthenticationScheme;
                    options.DefaultAuthenticateScheme = TestAuthHandler.AuthenticationScheme;
                    options.DefaultChallengeScheme = TestAuthHandler.AuthenticationScheme;
                });
            }
        });
    }
}
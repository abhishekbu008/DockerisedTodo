using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace TodoService.IntegrationTests.Support;

/// <summary>
/// Test-only authentication handler for endpoint tests that do not need real tokens:
/// roles are granted via the "X-Test-Role" header (comma-separated realm roles).
/// No header => anonymous => policies return 401.
/// Real-Keycloak flows are covered separately by AuthFlowTests.
/// </summary>
public sealed class TestAuthHandler : AuthenticationHandler<AuthenticationSchemeOptions>
{
    public const string AuthenticationScheme = "Test";
    public const string RoleHeader = "X-Test-Role";

    public TestAuthHandler(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder)
        : base(options, logger, encoder)
    {
    }

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var roles = Request.Headers[RoleHeader].ToString();
        if (string.IsNullOrWhiteSpace(roles))
        {
            return Task.FromResult(AuthenticateResult.NoResult());
        }

        var claims = new List<Claim>
        {
            new(ClaimTypes.Name, "integration-test-user"),
            new("typ", "Bearer"),
        };

        foreach (var role in roles.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            claims.Add(new Claim("role", role));
        }

        // RoleClaimType must be "role" (same as KeycloakAuthentication.RoleClaimType)
        // so RequireRole policies resolve the claims via IsInRole.
        var identity = new ClaimsIdentity(claims, AuthenticationScheme, nameType: ClaimTypes.Name, roleType: "role");
        var ticket = new AuthenticationTicket(new ClaimsPrincipal(identity), AuthenticationScheme);
        return Task.FromResult(AuthenticateResult.Success(ticket));
    }
}
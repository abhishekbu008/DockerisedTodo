using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using TodoService.Api.Configuration;

namespace TodoService.Api.Authentication;

/// <summary>
/// Keycloak JWT authentication using the framework's JwtBearer handler only — no custom
/// token validation. Keycloak specifics handled here:
///  - dual issuers (container + host URLs) via Keycloak__Issuers,
///  - audience via the "azp" claim (Keycloak does not emit "aud" for API clients),
///  - realm_access.roles and resource_access.<client>.roles flattened into "role" claims
///    for RequireRole policies.
/// </summary>
public static class KeycloakAuthentication
{
    private const string RoleClaimType = "role";

    public static IServiceCollection AddKeycloakAuthentication(
        this IServiceCollection services,
        IConfiguration configuration,
        IHostEnvironment? environment = null)
    {
        services.Configure<KeycloakOptions>(configuration.GetSection(KeycloakOptions.SectionName));

        var keycloak = configuration.GetSection(KeycloakOptions.SectionName).Get<KeycloakOptions>()
            ?? throw new InvalidOperationException($"Configuration section '{KeycloakOptions.SectionName}' is missing.");

        if (string.IsNullOrWhiteSpace(keycloak.Authority))
        {
            throw new InvalidOperationException("Keycloak__Authority must be configured (e.g. http://localhost:8080/realms/todo).");
        }

        var isDevelopment = string.Equals(environment?.EnvironmentName, "Development", StringComparison.OrdinalIgnoreCase);

        services
            .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                // Keep original claim names (no .NET URI mapping) so Keycloak claims work as-is.
                options.MapInboundClaims = false;

                // Secure default; http is only acceptable for local development.
                options.RequireHttpsMetadata = keycloak.RequireHttpsMetadata ?? !isDevelopment;

                options.Authority = keycloak.Authority;

                // The authority is always accepted; Keycloak__Issuers adds additional
                // accepted issuers (e.g. container vs host URLs for the same realm).
                var acceptedIssuers = new List<string> { keycloak.Authority };
                acceptedIssuers.AddRange(keycloak.Issuers);

                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidIssuers = acceptedIssuers
                        .Select(issuer => issuer.TrimEnd('/'))
                        .Distinct(StringComparer.OrdinalIgnoreCase)
                        .ToArray(),
                    ValidateIssuer = true,
                    ValidateLifetime = true,
                    ValidateIssuerSigningKey = true,
                    ClockSkew = TimeSpan.FromSeconds(30),

                    // Keycloak identifies the requesting client via "azp"; audience is validated
                    // in OnTokenValidated because "aud" is not emitted for API clients.
                    ValidateAudience = false,

                    // Flat "role" claims are added from realm_access / resource_access below.
                    RoleClaimType = RoleClaimType,
                };

                options.Events = new JwtBearerEvents
                {
                    OnTokenValidated = context =>
                    {
                        ValidateAudienceClaim(context, keycloak);
                        AddKeycloakRoleClaims(context);
                        return Task.CompletedTask;
                    },
                };
            });

        services.AddAuthorization(options =>
        {
            options.AddPolicy(AuthorizationPolicies.TodosRead, policy => policy
                .RequireAuthenticatedUser()
                .RequireClaim("typ", "Bearer"));

            options.AddPolicy(AuthorizationPolicies.TodosWrite, policy => policy
                .RequireAuthenticatedUser()
                .RequireRole("user", "admin"));

            options.AddPolicy(AuthorizationPolicies.TodosAdmin, policy => policy
                .RequireAuthenticatedUser()
                .RequireRole("admin"));
        });

        return services;
    }

    private static void ValidateAudienceClaim(TokenValidatedContext context, KeycloakOptions keycloak)
    {
        if (string.IsNullOrWhiteSpace(keycloak.Audience))
        {
            return;
        }

        var azp = context.Principal?.FindFirst("azp")?.Value;
        if (!string.Equals(azp, keycloak.Audience, StringComparison.Ordinal))
        {
            context.Fail($"Token was not issued for client '{keycloak.Audience}' (azp: '{azp}').");
        }
    }

    private static void AddKeycloakRoleClaims(TokenValidatedContext context)
    {
        if (context.Principal?.Identity is not ClaimsIdentity identity)
        {
            return;
        }

        // realm_access: {"roles":["user","admin"]} -> flat "role" claims.
        AddRolesFromJson(identity, context.Principal.FindFirst("realm_access")?.Value, "roles");

        // resource_access: {"todo-api":{"roles":["todo-manager"]}} -> flat "role" claims
        // for every client (Keycloak groups client roles per client ID).
        var resourceAccessJson = context.Principal.FindFirst("resource_access")?.Value;
        if (resourceAccessJson is null)
        {
            return;
        }

        try
        {
            using var document = JsonDocument.Parse(resourceAccessJson);
            foreach (var client in document.RootElement.EnumerateObject())
            {
                AddRolesFromJson(identity, client.Value.GetRawText(), propertyName: "roles");
            }
        }
        catch (JsonException)
        {
            // Malformed claim payloads are ignored; missing roles simply fail authorization.
        }
    }

    private static void AddRolesFromJson(ClaimsIdentity identity, string? json, string? propertyName)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return;
        }

        try
        {
            using var document = JsonDocument.Parse(json);

            var element = document.RootElement;
            if (propertyName is not null)
            {
                if (!element.TryGetProperty(propertyName, out element) || element.ValueKind != JsonValueKind.Array)
                {
                    return;
                }
            }
            else if (element.ValueKind != JsonValueKind.Array)
            {
                return;
            }

            foreach (var role in element.EnumerateArray())
            {
                if (role.ValueKind != JsonValueKind.String)
                {
                    continue;
                }

                var value = role.GetString()!;
                if (!identity.HasClaim(RoleClaimType, value))
                {
                    identity.AddClaim(new Claim(RoleClaimType, value));
                }
            }
        }
        catch (JsonException)
        {
            // Ignore malformed claim payloads.
        }
    }
}
namespace TodoService.Api.Configuration;

/// <summary>
/// Strongly typed Keycloak/JWT settings, bound from the "Keycloak" configuration section.
/// Environment variables use the double-underscore form: Keycloak__Authority, Keycloak__Issuers__0, ...
/// </summary>
public sealed class KeycloakOptions
{
    public const string SectionName = "Keycloak";

    /// <summary>Realm authority used for OIDC discovery and JWKS (e.g. http://keycloak:8080/realms/todo).</summary>
    public string Authority { get; set; } = string.Empty;

    /// <summary>Expected API client id (validated against the token's "azp" claim).</summary>
    public string Audience { get; set; } = string.Empty;

    /// <summary>
    /// Issuers accepted in access tokens. Defaults to [Authority] when empty.
    /// Local development usually needs BOTH the container URL (http://keycloak:8080/realms/todo)
    /// and the host URL (http://localhost:8080/realms/todo) because tokens are observed from both sides.
    /// </summary>
    public IList<string> Issuers { get; set; } = [];

    /// <summary>
    /// Overrides whether OIDC metadata must be fetched over HTTPS.
    /// Default: true, except in the Development environment (local http Keycloak).
    /// Only disable for internal cluster-local http endpoints — never for public-internet traffic.
    /// </summary>
    public bool? RequireHttpsMetadata { get; set; }
}
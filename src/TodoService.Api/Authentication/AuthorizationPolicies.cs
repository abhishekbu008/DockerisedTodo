namespace TodoService.Api.Authentication;

/// <summary>
/// Reusable authorization policies. Role model lives in the Keycloak realm
/// (deploy/keycloak/todo-realm.json): realm roles "user" and "admin".
/// </summary>
public static class AuthorizationPolicies
{
    /// <summary>Claims-based: any authenticated user presenting an OIDC access token ("typ": "Bearer").</summary>
    public const string TodosRead = "Todos.Read";

    /// <summary>Role-based: realm role "user" or "admin".</summary>
    public const string TodosWrite = "Todos.Write";

    /// <summary>Role-based: elevated realm role "admin" (e.g. destructive operations).</summary>
    public const string TodosAdmin = "Todos.Admin";
}
namespace TodoService.Api.Configuration;

/// <summary>
/// Fail-fast startup validation: the service refuses to start with missing required
/// configuration instead of falling back to insecure defaults.
/// </summary>
public static class StartupValidation
{
    public static void ValidateRequiredConfiguration(IConfiguration configuration)
    {
        var problems = new List<string>();

        if (string.IsNullOrWhiteSpace(configuration.GetConnectionString("DefaultConnection")))
        {
            problems.Add("ConnectionStrings__DefaultConnection is required (see .env.example).");
        }

        var keycloak = configuration.GetSection(KeycloakOptions.SectionName).Get<KeycloakOptions>();

        if (keycloak is null || string.IsNullOrWhiteSpace(keycloak.Authority))
        {
            problems.Add("Keycloak__Authority is required (e.g. http://localhost:8080/realms/todo).");
        }

        if (keycloak is null || string.IsNullOrWhiteSpace(keycloak.Audience))
        {
            problems.Add("Keycloak__Audience is required (the todo-api client id).");
        }

        if (problems.Count > 0)
        {
            throw new InvalidOperationException(
                "Startup configuration validation failed:" + Environment.NewLine +
                string.Join(Environment.NewLine, problems.Select(problem => $" - {problem}")));
        }
    }
}
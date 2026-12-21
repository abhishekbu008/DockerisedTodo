using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace TodoService.Api.HealthChecks;

/// <summary>
/// Health endpoints (anonymous by design — they expose no business data):
///  - /health/live  : liveness, no dependencies (process is up).
///  - /health/ready : readiness, dependencies must be reachable (SQL Server).
///  - /health       : aggregate of all registered checks.
/// Used by Kubernetes probes and documented for local verification with curl.
/// </summary>
public static class HealthEndpoints
{
    public static IEndpointRouteBuilder MapHealthEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapHealthChecks("/health/live", CreateOptions(registration => false));

        app.MapHealthChecks("/health/ready", CreateOptions(registration => registration.Tags.Contains("ready")));

        app.MapHealthChecks("/health", CreateOptions());

        return app;
    }

    private static HealthCheckOptions CreateOptions(Func<HealthCheckRegistration, bool>? predicate = null) => new()
    {
        Predicate = predicate ?? (_ => true),
        ResponseWriter = WriteJsonResponseAsync,
    };

    private static Task WriteJsonResponseAsync(HttpContext context, HealthReport report) =>
        context.Response.WriteAsJsonAsync(new
        {
            status = report.Status.ToString(),
            totalDuration = report.TotalDuration.ToString(),
            entries = report.Entries.ToDictionary(
                entry => entry.Key,
                entry => new
                {
                    status = entry.Value.Status.ToString(),
                    description = entry.Value.Description,
                }),
        });
}
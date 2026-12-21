using Asp.Versioning;
using TodoService.Api.Authentication;
using TodoService.Api.Configuration;
using TodoService.Api.Endpoints;
using TodoService.Api.Exceptions;
using TodoService.Api.HealthChecks;
using TodoService.Api.Middleware;
using TodoService.Application;
using TodoService.Infrastructure;
using TodoService.Infrastructure.Persistence;

// Development-only convenience: load the repository .env into process environment
// variables BEFORE the host snapshots them (the environment-variables configuration
// source is fixed when the builder is constructed, so this must run before CreateBuilder).
// - NoClobber: real environment variables (compose, kubectl, CI) always win.
// - TraversePath: finds the repository-root .env from any working directory.
// - The Development guard mirrors the host's own environment resolution
//   (ASPNETCORE_ENVIRONMENT, then DOTNET_ENVIRONMENT, then Production).
// .env is excluded from Git and from the Docker image; never load it in production.
var environmentName =
    Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT")
    ?? Environment.GetEnvironmentVariable("DOTNET_ENVIRONMENT")
    ?? "Production";
if (string.Equals(environmentName, "Development", StringComparison.OrdinalIgnoreCase))
{
    DotNetEnv.Env.NoClobber().TraversePath().Load();
}

var builder = WebApplication.CreateBuilder(args);

// Fail fast when required configuration is missing — no insecure fallbacks.
StartupValidation.ValidateRequiredConfiguration(builder.Configuration);

// API versioning: negotiate via the "api-version" header; defaults to 1.0 when unspecified.
builder.Services.AddApiVersioning(options =>
{
    options.DefaultApiVersion = new ApiVersion(1, 0);
    options.AssumeDefaultVersionWhenUnspecified = true;
    options.ReportApiVersions = true;
    options.ApiVersionReader = new HeaderApiVersionReader("api-version");
});

// Layers (composition root).
builder.Services.AddApplicationServices();
builder.Services.AddInfrastructureServices(builder.Configuration);
builder.Services.AddKeycloakAuthentication(builder.Configuration, builder.Environment);

// Errors: RFC 9457 ProblemDetails + global exception handler.
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ApiExceptionHandler>();

// OpenAPI document at /openapi/v1.json (mapped in Development).
builder.Services.AddOpenApi();

var app = builder.Build();

app.UseExceptionHandler();
app.UseSecurityHeaders();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

// Health & operational endpoints (anonymous by design).
app.MapHealthEndpoints();

// Todo API (authentication required — policies applied per endpoint).
app.MapTodoEndpoints();

// Apply EF Core migrations at startup when enabled (dev/compose default),
// retrying until SQL Server is ready.
if (app.Configuration.GetValue<bool>("Database:MigrateOnStartup"))
{
    await app.Services.MigrateOnStartupAsync();
}

app.Run();

// Exposed for WebApplicationFactory in integration tests.
public partial class Program { }
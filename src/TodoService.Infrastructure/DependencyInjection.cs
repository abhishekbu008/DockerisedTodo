using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using TodoService.Application.Abstractions;
using TodoService.Infrastructure.Persistence;
using TodoService.Infrastructure.Time;

namespace TodoService.Infrastructure;

/// <summary>
/// Infrastructure-layer composition: EF Core SQL Server persistence, repositories,
/// time source and the database health check used by readiness probes.
/// </summary>
public static class InfrastructureDependencyInjection
{
    public const string DefaultConnectionStringName = "DefaultConnection";

    public static IServiceCollection AddInfrastructureServices(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString(DefaultConnectionStringName)
            ?? throw new InvalidOperationException(
                $"Connection string '{DefaultConnectionStringName}' is not configured. " +
                "Set the ConnectionStrings__DefaultConnection environment variable (see .env.example).");

        services.AddDbContext<TodoDbContext>(options => options.UseSqlServer(connectionString));

        services.AddScoped<ITodoRepository, TodoRepository>();
        services.AddSingleton<ITimeProvider, SystemTimeProvider>();

        // Readiness probe dependency: SQL Server connectivity.
        services.AddHealthChecks()
            .AddDbContextCheck<TodoDbContext>("sqlserver", tags: ["ready"]);

        return services;
    }
}
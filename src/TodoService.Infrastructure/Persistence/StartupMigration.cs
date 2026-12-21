using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace TodoService.Infrastructure.Persistence;

/// <summary>
/// Applies EF Core migrations at startup, retrying while SQL Server is still starting
/// (container boot ordering, restarts, first deployment). Never logs connection details.
/// </summary>
public static class StartupMigration
{
    public static async Task MigrateOnStartupAsync(
        this IServiceProvider services,
        int maxAttempts = 10,
        TimeSpan? retryDelay = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(services);

        using var scope = services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<TodoDbContext>();
        var delay = retryDelay ?? TimeSpan.FromSeconds(3);

        for (var attempt = 1; ; attempt++)
        {
            try
            {
                await dbContext.Database.MigrateAsync(cancellationToken);
                return;
            }
            catch (SqlException) when (attempt < maxAttempts)
            {
                // SQL Server is not accepting connections yet — wait and retry.
                await Task.Delay(delay, cancellationToken);
            }
        }
    }
}
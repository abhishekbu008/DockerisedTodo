using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace TodoService.Infrastructure.Persistence;

/// <summary>
/// Design-time factory used ONLY by the EF Core CLI (dotnet ef) when creating/applying migrations.
/// It contains no real credentials — provide the connection string through the
/// ConnectionStrings__DefaultConnection environment variable when running dotnet ef.
/// </summary>
public sealed class TodoDbContextFactory : IDesignTimeDbContextFactory<TodoDbContext>
{
    public TodoDbContext CreateDbContext(string[] args)
    {
        var connectionString =
            Environment.GetEnvironmentVariable("ConnectionStrings__DefaultConnection")
            ?? "Server=localhost,1433;Database=TodoDb;User Id=sa;Password=not-a-real-password;set-env-var;TrustServerCertificate=True;";

        var options = new DbContextOptionsBuilder<TodoDbContext>()
            .UseSqlServer(connectionString)
            .Options;

        return new TodoDbContext(options);
    }
}
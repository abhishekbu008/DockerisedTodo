using Microsoft.EntityFrameworkCore;
using TodoService.Application.Abstractions;
using TodoService.Domain.Entities;

namespace TodoService.Infrastructure.Persistence;

/// <summary>EF Core implementation of <see cref="ITodoRepository"/>.</summary>
public sealed class TodoRepository(TodoDbContext dbContext) : ITodoRepository
{
    public Task<Todo?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
        => dbContext.Todos.FirstOrDefaultAsync(todo => todo.Id == id, cancellationToken);

    public async Task<(IReadOnlyList<Todo> Items, int TotalCount)> GetPagedAsync(
        int page,
        int pageSize,
        CancellationToken cancellationToken)
    {
        // Stable ordering (CreatedAt desc, Id tie-breaker) so pagination is deterministic.
        var query = dbContext.Todos
            .OrderByDescending(todo => todo.CreatedAt)
            .ThenBy(todo => todo.Id);

        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }

    public Task AddAsync(Todo todo, CancellationToken cancellationToken)
        => dbContext.Todos.AddAsync(todo, cancellationToken).AsTask();

    public Task RemoveAsync(Todo todo, CancellationToken cancellationToken)
    {
        dbContext.Todos.Remove(todo);
        return Task.CompletedTask;
    }

    public Task<int> SaveChangesAsync(CancellationToken cancellationToken)
        => dbContext.SaveChangesAsync(cancellationToken);
}
using TodoService.Domain.Entities;

namespace TodoService.Application.Abstractions;

/// <summary>
/// Persistence abstraction for todos. Implemented by the Infrastructure layer
/// (dependency inversion: the inner layers define, the outer layers implement).
/// Deliberately not a generic repository — only what the Todo use cases need.
/// </summary>
public interface ITodoRepository
{
    Task<Todo?> GetByIdAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>Returns one page of todos, newest first (CreatedAt descending).</summary>
    Task<(IReadOnlyList<Todo> Items, int TotalCount)> GetPagedAsync(int page, int pageSize, CancellationToken cancellationToken);

    Task AddAsync(Todo todo, CancellationToken cancellationToken);

    Task RemoveAsync(Todo todo, CancellationToken cancellationToken);

    Task<int> SaveChangesAsync(CancellationToken cancellationToken);
}
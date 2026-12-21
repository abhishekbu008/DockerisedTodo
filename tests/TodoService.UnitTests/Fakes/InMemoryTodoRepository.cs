using TodoService.Application.Abstractions;
using TodoService.Domain.Entities;

namespace TodoService.UnitTests.Fakes;

/// <summary>In-memory stand-in for <see cref="ITodoRepository"/>. Unit tests never touch a database.</summary>
public sealed class InMemoryTodoRepository : ITodoRepository
{
    private readonly Dictionary<Guid, Todo> _store = new();

    public int SaveChangesCallCount { get; private set; }

    public int Count => _store.Count;

    public Task<Todo?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
        => Task.FromResult(_store.GetValueOrDefault(id));

    public Task<(IReadOnlyList<Todo> Items, int TotalCount)> GetPagedAsync(int page, int pageSize, CancellationToken cancellationToken)
    {
        var ordered = _store.Values
            .OrderByDescending(todo => todo.CreatedAt)
            .ThenBy(todo => todo.Id)
            .ToList();

        IReadOnlyList<Todo> items = ordered.Skip((page - 1) * pageSize).Take(pageSize).ToList();
        return Task.FromResult((items, ordered.Count));
    }

    public Task AddAsync(Todo todo, CancellationToken cancellationToken)
    {
        _store[todo.Id] = todo;
        return Task.CompletedTask;
    }

    public Task RemoveAsync(Todo todo, CancellationToken cancellationToken)
    {
        _store.Remove(todo.Id);
        return Task.CompletedTask;
    }

    public Task<int> SaveChangesAsync(CancellationToken cancellationToken)
    {
        SaveChangesCallCount++;
        return Task.FromResult(1);
    }
}
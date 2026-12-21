using TodoService.Application.Abstractions;
using TodoService.Application.Exceptions;

namespace TodoService.Application.Features.Todos;

/// <summary>Use case: mark a todo completed (idempotent).</summary>
public sealed class CompleteTodoHandler(ITodoRepository repository, ITimeProvider timeProvider)
{
    public async Task HandleAsync(Guid id, CancellationToken cancellationToken)
    {
        var todo = await repository.GetByIdAsync(id, cancellationToken)
            ?? throw new TodoNotFoundException(id);

        todo.Complete(timeProvider.UtcNow);
        await repository.SaveChangesAsync(cancellationToken);
    }
}
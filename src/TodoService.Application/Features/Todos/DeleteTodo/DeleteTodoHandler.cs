using TodoService.Application.Abstractions;
using TodoService.Application.Exceptions;

namespace TodoService.Application.Features.Todos;

/// <summary>Use case: delete a todo.</summary>
public sealed class DeleteTodoHandler(ITodoRepository repository)
{
    public async Task HandleAsync(Guid id, CancellationToken cancellationToken)
    {
        var todo = await repository.GetByIdAsync(id, cancellationToken)
            ?? throw new TodoNotFoundException(id);

        await repository.RemoveAsync(todo, cancellationToken);
        await repository.SaveChangesAsync(cancellationToken);
    }
}
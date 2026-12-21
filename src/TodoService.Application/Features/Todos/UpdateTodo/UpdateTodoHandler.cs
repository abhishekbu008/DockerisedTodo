using TodoService.Application.Abstractions;
using TodoService.Application.Exceptions;

namespace TodoService.Application.Features.Todos;

/// <summary>Use case: update a todo's mutable fields.</summary>
public sealed class UpdateTodoHandler(ITodoRepository repository, ITimeProvider timeProvider)
{
    public async Task<TodoItemDto> HandleAsync(Guid id, UpdateTodoCommand command, CancellationToken cancellationToken)
    {
        var todo = await repository.GetByIdAsync(id, cancellationToken)
            ?? throw new TodoNotFoundException(id);

        todo.Update(command.Title, command.Description, command.DueDate, timeProvider.UtcNow);
        await repository.SaveChangesAsync(cancellationToken);

        return TodoItemDto.FromEntity(todo);
    }
}
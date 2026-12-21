using TodoService.Application.Abstractions;
using TodoService.Domain.Entities;

namespace TodoService.Application.Features.Todos;

/// <summary>Use case: create a todo.</summary>
public sealed class CreateTodoHandler(ITodoRepository repository, ITimeProvider timeProvider)
{
    public async Task<TodoItemDto> HandleAsync(CreateTodoCommand command, CancellationToken cancellationToken)
    {
        var todo = Todo.Create(command.Title, command.Description, command.DueDate, timeProvider.UtcNow);

        await repository.AddAsync(todo, cancellationToken);
        await repository.SaveChangesAsync(cancellationToken);

        return TodoItemDto.FromEntity(todo);
    }
}
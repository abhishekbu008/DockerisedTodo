using TodoService.Application.Abstractions;
using TodoService.Application.Exceptions;

namespace TodoService.Application.Features.Todos;

/// <summary>Use case: fetch a single todo by id.</summary>
public sealed class GetTodoByIdHandler(ITodoRepository repository)
{
    public async Task<TodoItemDto> HandleAsync(Guid id, CancellationToken cancellationToken)
    {
        var todo = await repository.GetByIdAsync(id, cancellationToken)
            ?? throw new TodoNotFoundException(id);

        return TodoItemDto.FromEntity(todo);
    }
}
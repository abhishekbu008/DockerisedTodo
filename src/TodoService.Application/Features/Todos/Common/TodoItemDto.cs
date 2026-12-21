using TodoService.Domain.Entities;

namespace TodoService.Application.Features.Todos;

/// <summary>Read model returned by todo use cases.</summary>
public sealed record TodoItemDto(
    Guid Id,
    string Title,
    string? Description,
    bool IsCompleted,
    DateTime CreatedAt,
    DateTime UpdatedAt,
    DateTime? DueDate)
{
    public static TodoItemDto FromEntity(Todo todo) => new(
        todo.Id,
        todo.Title,
        todo.Description,
        todo.IsCompleted,
        todo.CreatedAt,
        todo.UpdatedAt,
        todo.DueDate);
}
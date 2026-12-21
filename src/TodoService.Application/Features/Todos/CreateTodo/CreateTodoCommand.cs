namespace TodoService.Application.Features.Todos;

/// <summary>Input for the create-todo use case.</summary>
public sealed record CreateTodoCommand(string Title, string? Description, DateTime? DueDate);
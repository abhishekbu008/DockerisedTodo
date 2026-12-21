namespace TodoService.Application.Features.Todos;

/// <summary>Input for the update-todo use case. The todo id comes from the route.</summary>
public sealed record UpdateTodoCommand(string Title, string? Description, DateTime? DueDate);
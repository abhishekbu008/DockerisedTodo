namespace TodoService.Application.Features.Todos;

/// <summary>Query: one page of todos (newest first). Defaults applied by the API layer.</summary>
public sealed record GetTodosQuery(int Page = 1, int PageSize = 20);
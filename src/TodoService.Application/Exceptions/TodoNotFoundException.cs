namespace TodoService.Application.Exceptions;

/// <summary>Raised when a todo cannot be found. Mapped to HTTP 404 by the API layer.</summary>
public sealed class TodoNotFoundException : Exception
{
    public Guid TodoId { get; }

    public TodoNotFoundException(Guid todoId)
        : base($"Todo '{todoId}' was not found.")
    {
        TodoId = todoId;
    }
}
namespace TodoService.Domain.Exceptions;

/// <summary>Raised when a todo operation violates a business rule (e.g. an invalid title).</summary>
public sealed class TodoValidationException : DomainException
{
    public TodoValidationException(string message) : base(message)
    {
    }
}
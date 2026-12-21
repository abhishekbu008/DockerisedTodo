namespace TodoService.Domain.Exceptions;

/// <summary>
/// Base type for all business-rule violations raised by the domain.
/// The API layer maps these to HTTP 400 ProblemDetails responses.
/// </summary>
public class DomainException : Exception
{
    public DomainException(string message) : base(message)
    {
    }
}
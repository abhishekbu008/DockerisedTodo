namespace TodoService.Application.Abstractions;

/// <summary>Abstracts the current time so use cases are deterministic and testable.</summary>
public interface ITimeProvider
{
    DateTime UtcNow { get; }
}
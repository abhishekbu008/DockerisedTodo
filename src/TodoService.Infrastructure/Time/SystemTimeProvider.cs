using TodoService.Application.Abstractions;

namespace TodoService.Infrastructure.Time;

/// <summary>Production time source. Tests substitute a deterministic fake.</summary>
public sealed class SystemTimeProvider : ITimeProvider
{
    public DateTime UtcNow => DateTime.UtcNow;
}
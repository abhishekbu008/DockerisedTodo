using TodoService.Application.Abstractions;

namespace TodoService.UnitTests.Fakes;

/// <summary>Deterministic time source so tests never depend on the wall clock.</summary>
public sealed class FakeTimeProvider : ITimeProvider
{
    public DateTime Current { get; set; } = new(2026, 12, 21, 12, 0, 0, DateTimeKind.Utc);

    public DateTime UtcNow => Current;

    public DateTime Advance(TimeSpan delta)
    {
        Current = Current.Add(delta);
        return Current;
    }
}
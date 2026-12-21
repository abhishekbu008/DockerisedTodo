using TodoService.Domain.Exceptions;

namespace TodoService.Domain.Entities;

/// <summary>
/// Aggregate root for a single todo item. All business rules live here;
/// the Domain layer has no infrastructure or framework dependencies.
/// </summary>
public sealed class Todo
{
    public const int MaxTitleLength = 200;
    public const int MaxDescriptionLength = 2000;

    /// <summary>Required by EF Core materialization.</summary>
    private Todo() { }

    public Guid Id { get; private init; }

    public string Title { get; private set; } = null!;

    public string? Description { get; private set; }

    public bool IsCompleted { get; private set; }

    public DateTime CreatedAt { get; private init; }

    public DateTime UpdatedAt { get; private set; }

    public DateTime? DueDate { get; private set; }

    /// <summary>Creates a new todo, enforcing all business rules. Timestamps must be UTC.</summary>
    public static Todo Create(string title, string? description, DateTime? dueDate, DateTime utcNow)
    {
        return new Todo
        {
            Id = Guid.CreateVersion7(),
            Title = ValidateTitle(title),
            Description = ValidateDescription(description),
            IsCompleted = false,
            CreatedAt = EnsureUtc(utcNow),
            UpdatedAt = EnsureUtc(utcNow),
            DueDate = dueDate,
        };
    }

    /// <summary>Updates mutable fields. Completion state changes only via <see cref="Complete"/>.</summary>
    public void Update(string title, string? description, DateTime? dueDate, DateTime utcNow)
    {
        // Validate before mutating so a rejected update leaves the entity unchanged.
        var validatedTitle = ValidateTitle(title);
        var validatedDescription = ValidateDescription(description);

        Title = validatedTitle;
        Description = validatedDescription;
        DueDate = dueDate;
        UpdatedAt = EnsureUtc(utcNow);
    }

    /// <summary>Marks the todo completed. Idempotent: completing an already-completed todo is a no-op.</summary>
    public void Complete(DateTime utcNow)
    {
        if (IsCompleted)
        {
            return;
        }

        IsCompleted = true;
        UpdatedAt = EnsureUtc(utcNow);
    }

    private static string ValidateTitle(string title)
    {
        var trimmed = title?.Trim() ?? string.Empty;

        if (trimmed.Length == 0)
        {
            throw new TodoValidationException("Todo title is required.");
        }

        if (trimmed.Length > MaxTitleLength)
        {
            throw new TodoValidationException($"Todo title must not exceed {MaxTitleLength} characters.");
        }

        return trimmed;
    }

    private static string? ValidateDescription(string? description)
    {
        if (description is null)
        {
            return null;
        }

        var trimmed = description.Trim();

        if (trimmed.Length > MaxDescriptionLength)
        {
            throw new TodoValidationException($"Todo description must not exceed {MaxDescriptionLength} characters.");
        }

        return trimmed.Length == 0 ? null : trimmed;
    }

    private static DateTime EnsureUtc(DateTime value) => value.Kind switch
    {
        DateTimeKind.Utc => value,
        DateTimeKind.Unspecified => DateTime.SpecifyKind(value, DateTimeKind.Utc),
        _ => value.ToUniversalTime(),
    };
}
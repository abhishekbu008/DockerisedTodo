using TodoService.Domain.Entities;
using TodoService.Domain.Exceptions;
using Xunit;

namespace TodoService.UnitTests.Domain;

public class TodoTests
{
    private static readonly DateTime Now = new(2026, 12, 21, 12, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Create_WithValidData_InitializesEntity()
    {
        var dueDate = new DateTime(2027, 1, 15, 0, 0, 0, DateTimeKind.Utc);

        var todo = Todo.Create("  Buy milk  ", "From the store", dueDate, Now);

        Assert.NotEqual(Guid.Empty, todo.Id);
        Assert.Equal("Buy milk", todo.Title);
        Assert.Equal("From the store", todo.Description);
        Assert.False(todo.IsCompleted);
        Assert.Equal(Now, todo.CreatedAt);
        Assert.Equal(Now, todo.UpdatedAt);
        Assert.Equal(dueDate, todo.DueDate);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void Create_WithInvalidTitle_ThrowsTodoValidationException(string? title)
        => Assert.Throws<TodoValidationException>(() => Todo.Create(title!, null, null, Now));

    [Fact]
    public void Create_WithTitleLongerThanMaximum_ThrowsTodoValidationException()
        => Assert.Throws<TodoValidationException>(
            () => Todo.Create(new string('t', Todo.MaxTitleLength + 1), null, null, Now));

    [Fact]
    public void Create_WithDescriptionLongerThanMaximum_ThrowsTodoValidationException()
        => Assert.Throws<TodoValidationException>(
            () => Todo.Create("valid", new string('d', Todo.MaxDescriptionLength + 1), null, Now));

    [Fact]
    public void Create_AllowsNullDescriptionAndDueDate()
    {
        var todo = Todo.Create("standalone task", null, null, Now);

        Assert.Null(todo.Description);
        Assert.Null(todo.DueDate);
    }

    [Fact]
    public void Complete_MarksCompletedAndUpdatesTimestamp()
    {
        var todo = Todo.Create("task", null, null, Now);
        var later = Now.AddMinutes(30);

        todo.Complete(later);

        Assert.True(todo.IsCompleted);
        Assert.Equal(later, todo.UpdatedAt);
        Assert.Equal(Now, todo.CreatedAt);
    }

    [Fact]
    public void Complete_WhenAlreadyCompleted_IsIdempotent()
    {
        var todo = Todo.Create("task", null, null, Now);
        todo.Complete(Now.AddMinutes(30));
        var updatedAtAfterFirstCompletion = todo.UpdatedAt;

        todo.Complete(Now.AddHours(5));

        Assert.True(todo.IsCompleted);
        Assert.Equal(updatedAtAfterFirstCompletion, todo.UpdatedAt);
    }

    [Fact]
    public void Update_ChangesFieldsAndTimestamp()
    {
        var todo = Todo.Create("old title", "old description", null, Now);
        var later = Now.AddHours(1);
        var newDueDate = new DateTime(2027, 3, 1, 0, 0, 0, DateTimeKind.Utc);

        todo.Update("new title", "new description", newDueDate, later);

        Assert.Equal("new title", todo.Title);
        Assert.Equal("new description", todo.Description);
        Assert.Equal(newDueDate, todo.DueDate);
        Assert.Equal(later, todo.UpdatedAt);
        Assert.False(todo.IsCompleted);
    }

    [Fact]
    public void Update_CanClearDescriptionAndDueDate()
    {
        var todo = Todo.Create("task", "description", new DateTime(2027, 1, 1, 0, 0, 0, DateTimeKind.Utc), Now);

        todo.Update("task", null, null, Now.AddHours(1));

        Assert.Null(todo.Description);
        Assert.Null(todo.DueDate);
    }

    [Fact]
    public void Update_WithInvalidTitle_ThrowsAndLeavesTodoUnchanged()
    {
        var todo = Todo.Create("good title", null, null, Now);

        Assert.Throws<TodoValidationException>(() => todo.Update("  ", null, null, Now.AddHours(1)));

        Assert.Equal("good title", todo.Title);
        Assert.Equal(Now, todo.UpdatedAt);
    }
}
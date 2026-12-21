using TodoService.Application.Exceptions;
using TodoService.Application.Features.Todos;
using TodoService.Domain.Entities;
using TodoService.UnitTests.Fakes;
using Xunit;

namespace TodoService.UnitTests.Application;

public class UpdateTodoHandlerTests
{
    private static readonly DateTime BaseTime = new(2026, 12, 21, 12, 0, 0, DateTimeKind.Utc);

    private readonly FakeTimeProvider _time = new();
    private readonly InMemoryTodoRepository _repository = new();

    [Fact]
    public async Task HandleAsync_UpdatesFieldsAndTimestamp()
    {
        var existing = Todo.Create("old title", "old description", null, BaseTime);
        await _repository.AddAsync(existing, CancellationToken.None);

        var later = BaseTime.AddHours(1);
        _time.Current = later;
        var newDueDate = new DateTime(2027, 3, 1, 0, 0, 0, DateTimeKind.Utc);

        var handler = new UpdateTodoHandler(_repository, _time);
        var dto = await handler.HandleAsync(
            existing.Id,
            new UpdateTodoCommand("new title", null, newDueDate),
            CancellationToken.None);

        Assert.Equal(existing.Id, dto.Id);
        Assert.Equal("new title", dto.Title);
        Assert.Null(dto.Description);
        Assert.Equal(newDueDate, dto.DueDate);
        Assert.Equal(later, dto.UpdatedAt);
        Assert.Equal(BaseTime, dto.CreatedAt);
    }

    [Fact]
    public async Task HandleAsync_WhenTodoMissing_ThrowsTodoNotFoundException()
    {
        var handler = new UpdateTodoHandler(_repository, _time);

        await Assert.ThrowsAsync<TodoNotFoundException>(
            () => handler.HandleAsync(Guid.CreateVersion7(), new UpdateTodoCommand("t", null, null), CancellationToken.None));
    }
}
using TodoService.Application.Exceptions;
using TodoService.Application.Features.Todos;
using TodoService.Domain.Entities;
using TodoService.UnitTests.Fakes;
using Xunit;

namespace TodoService.UnitTests.Application;

public class CompleteTodoHandlerTests
{
    private static readonly DateTime BaseTime = new(2026, 12, 21, 12, 0, 0, DateTimeKind.Utc);

    private readonly FakeTimeProvider _time = new();
    private readonly InMemoryTodoRepository _repository = new();

    [Fact]
    public async Task HandleAsync_MarksTodoCompleted()
    {
        var todo = Todo.Create("task", null, null, BaseTime);
        await _repository.AddAsync(todo, CancellationToken.None);

        var later = BaseTime.AddMinutes(15);
        _time.Current = later;

        var handler = new CompleteTodoHandler(_repository, _time);
        await handler.HandleAsync(todo.Id, CancellationToken.None);

        Assert.True(todo.IsCompleted);
        Assert.Equal(later, todo.UpdatedAt);
        Assert.Equal(1, _repository.SaveChangesCallCount);
    }

    [Fact]
    public async Task HandleAsync_WhenTodoMissing_ThrowsTodoNotFoundException()
    {
        var handler = new CompleteTodoHandler(_repository, _time);

        await Assert.ThrowsAsync<TodoNotFoundException>(
            () => handler.HandleAsync(Guid.CreateVersion7(), CancellationToken.None));
    }
}
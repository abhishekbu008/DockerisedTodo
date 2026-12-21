using TodoService.Application.Exceptions;
using TodoService.Application.Features.Todos;
using TodoService.Domain.Entities;
using TodoService.UnitTests.Fakes;
using Xunit;

namespace TodoService.UnitTests.Application;

public class DeleteTodoHandlerTests
{
    private static readonly DateTime BaseTime = new(2026, 12, 21, 12, 0, 0, DateTimeKind.Utc);

    private readonly InMemoryTodoRepository _repository = new();

    [Fact]
    public async Task HandleAsync_RemovesTodo()
    {
        var todo = Todo.Create("task", null, null, BaseTime);
        await _repository.AddAsync(todo, CancellationToken.None);

        var handler = new DeleteTodoHandler(_repository);
        await handler.HandleAsync(todo.Id, CancellationToken.None);

        Assert.Equal(0, _repository.Count);
        Assert.Equal(1, _repository.SaveChangesCallCount);
    }

    [Fact]
    public async Task HandleAsync_WhenTodoMissing_ThrowsTodoNotFoundException()
    {
        var handler = new DeleteTodoHandler(_repository);

        await Assert.ThrowsAsync<TodoNotFoundException>(
            () => handler.HandleAsync(Guid.CreateVersion7(), CancellationToken.None));
    }
}
using TodoService.Application.Features.Todos;
using TodoService.Domain.Exceptions;
using TodoService.UnitTests.Fakes;
using Xunit;

namespace TodoService.UnitTests.Application;

public class CreateTodoHandlerTests
{
    private readonly FakeTimeProvider _time = new();
    private readonly InMemoryTodoRepository _repository = new();

    [Fact]
    public async Task HandleAsync_CreatesTodoAndPersists()
    {
        var handler = new CreateTodoHandler(_repository, _time);
        var dueDate = new DateTime(2027, 1, 15, 0, 0, 0, DateTimeKind.Utc);

        var dto = await handler.HandleAsync(
            new CreateTodoCommand("Write docs", "API documentation", dueDate),
            CancellationToken.None);

        Assert.Equal("Write docs", dto.Title);
        Assert.Equal("API documentation", dto.Description);
        Assert.Equal(dueDate, dto.DueDate);
        Assert.False(dto.IsCompleted);
        Assert.Equal(_time.UtcNow, dto.CreatedAt);
        Assert.Equal(1, _repository.Count);
        Assert.Equal(1, _repository.SaveChangesCallCount);
    }

    [Fact]
    public async Task HandleAsync_WhenTitleInvalid_ThrowsTodoValidationExceptionAndDoesNotPersist()
    {
        var handler = new CreateTodoHandler(_repository, _time);

        await Assert.ThrowsAsync<TodoValidationException>(
            () => handler.HandleAsync(new CreateTodoCommand("   ", null, null), CancellationToken.None));

        Assert.Equal(0, _repository.Count);
        Assert.Equal(0, _repository.SaveChangesCallCount);
    }
}
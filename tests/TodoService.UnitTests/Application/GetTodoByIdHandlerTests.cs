using TodoService.Application.Exceptions;
using TodoService.Application.Features.Todos;
using TodoService.Domain.Entities;
using TodoService.UnitTests.Fakes;
using Xunit;

namespace TodoService.UnitTests.Application;

public class GetTodoByIdHandlerTests
{
    private static readonly DateTime BaseTime = new(2026, 12, 21, 12, 0, 0, DateTimeKind.Utc);

    private readonly InMemoryTodoRepository _repository = new();

    [Fact]
    public async Task HandleAsync_ReturnsMappedDto()
    {
        var todo = Todo.Create("find me", "description", null, BaseTime);
        await _repository.AddAsync(todo, CancellationToken.None);

        var handler = new GetTodoByIdHandler(_repository);
        var dto = await handler.HandleAsync(todo.Id, CancellationToken.None);

        Assert.Equal(todo.Id, dto.Id);
        Assert.Equal("find me", dto.Title);
        Assert.Equal("description", dto.Description);
        Assert.False(dto.IsCompleted);
    }

    [Fact]
    public async Task HandleAsync_WhenTodoMissing_ThrowsTodoNotFoundException()
    {
        var handler = new GetTodoByIdHandler(_repository);

        await Assert.ThrowsAsync<TodoNotFoundException>(
            () => handler.HandleAsync(Guid.CreateVersion7(), CancellationToken.None));
    }
}
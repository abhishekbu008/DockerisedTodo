using TodoService.Application.Features.Todos;
using TodoService.Domain.Entities;
using TodoService.UnitTests.Fakes;
using Xunit;

namespace TodoService.UnitTests.Application;

public class GetTodosHandlerTests
{
    private static readonly DateTime BaseTime = new(2026, 12, 21, 12, 0, 0, DateTimeKind.Utc);

    private readonly InMemoryTodoRepository _repository = new();

    [Fact]
    public async Task HandleAsync_ReturnsNewestFirstWithPaginationMetadata()
    {
        await SeedTodos(3);

        var handler = new GetTodosHandler(_repository);
        var result = await handler.HandleAsync(new GetTodosQuery(Page: 1, PageSize: 2), CancellationToken.None);

        Assert.Equal(3, result.TotalCount);
        Assert.Equal(2, result.TotalPages);
        Assert.Equal(1, result.Page);
        Assert.Equal(2, result.PageSize);
        Assert.Equal(2, result.Items.Count);

        // Newest created first (BaseTime + 2h, then +1h).
        Assert.True(result.Items[0].CreatedAt > result.Items[1].CreatedAt);
    }

    [Fact]
    public async Task HandleAsync_ReturnsSecondPage()
    {
        await SeedTodos(3);

        var handler = new GetTodosHandler(_repository);
        var result = await handler.HandleAsync(new GetTodosQuery(Page: 2, PageSize: 2), CancellationToken.None);

        Assert.Single(result.Items);
        Assert.Equal(3, result.TotalCount);
        Assert.Equal(2, result.TotalPages);
    }

    [Fact]
    public async Task HandleAsync_WhenEmpty_ReturnsEmptyPage()
    {
        var handler = new GetTodosHandler(_repository);
        var result = await handler.HandleAsync(new GetTodosQuery(Page: 1, PageSize: 20), CancellationToken.None);

        Assert.Empty(result.Items);
        Assert.Equal(0, result.TotalCount);
        Assert.Equal(0, result.TotalPages);
    }

    private async Task SeedTodos(int count)
    {
        for (var i = 0; i < count; i++)
        {
            var todo = Todo.Create($"task {i}", null, null, BaseTime.AddHours(i));
            await _repository.AddAsync(todo, CancellationToken.None);
        }
    }
}
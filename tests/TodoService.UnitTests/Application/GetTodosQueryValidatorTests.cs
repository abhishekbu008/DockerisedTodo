using TodoService.Application.Features.Todos;
using Xunit;

namespace TodoService.UnitTests.Application;

public class GetTodosQueryValidatorTests
{
    private readonly GetTodosQueryValidator _validator = new();

    [Fact]
    public async Task ValidateAsync_WithValidQuery_IsValid()
    {
        var result = await _validator.ValidateAsync(new GetTodosQuery(Page: 1, PageSize: 20));

        Assert.True(result.IsValid);
    }

    [Theory]
    [InlineData(0, 20)]
    [InlineData(-1, 20)]
    public async Task ValidateAsync_WithPageBelowOne_IsInvalid(int page, int pageSize)
    {
        var result = await _validator.ValidateAsync(new GetTodosQuery(page, pageSize));

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.PropertyName == nameof(GetTodosQuery.Page));
    }

    [Theory]
    [InlineData(1, 0)]
    [InlineData(1, 101)]
    public async Task ValidateAsync_WithPageSizeOutOfRange_IsInvalid(int page, int pageSize)
    {
        var result = await _validator.ValidateAsync(new GetTodosQuery(page, pageSize));

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.PropertyName == nameof(GetTodosQuery.PageSize));
    }
}
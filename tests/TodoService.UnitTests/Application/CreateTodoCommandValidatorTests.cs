using TodoService.Application.Features.Todos;
using Xunit;

namespace TodoService.UnitTests.Application;

public class CreateTodoCommandValidatorTests
{
    private readonly CreateTodoCommandValidator _validator = new();

    [Fact]
    public async Task ValidateAsync_WithValidCommand_IsValid()
    {
        var result = await _validator.ValidateAsync(
            new CreateTodoCommand("valid title", "valid description", null));

        Assert.True(result.IsValid);
        Assert.Empty(result.Errors);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task ValidateAsync_WithEmptyTitle_IsInvalid(string title)
    {
        var result = await _validator.ValidateAsync(new CreateTodoCommand(title, null, null));

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.PropertyName == nameof(CreateTodoCommand.Title));
    }

    [Fact]
    public async Task ValidateAsync_WithTitleTooLong_IsInvalid()
    {
        var result = await _validator.ValidateAsync(
            new CreateTodoCommand(new string('t', 201), null, null));

        Assert.False(result.IsValid);
    }

    [Fact]
    public async Task ValidateAsync_WithDescriptionTooLong_IsInvalid()
    {
        var result = await _validator.ValidateAsync(
            new CreateTodoCommand("valid", new string('d', 2001), null));

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.PropertyName == nameof(CreateTodoCommand.Description));
    }
}
using FluentValidation;

namespace TodoService.Application.Features.Todos;

/// <summary>Edge validation for <see cref="GetTodosQuery"/> (pagination bounds).</summary>
public sealed class GetTodosQueryValidator : AbstractValidator<GetTodosQuery>
{
    public const int MaxPageSize = 100;

    public GetTodosQueryValidator()
    {
        RuleFor(x => x.Page)
            .GreaterThanOrEqualTo(1)
            .WithMessage("Page must be at least 1.");

        RuleFor(x => x.PageSize)
            .InclusiveBetween(1, MaxPageSize)
            .WithMessage($"PageSize must be between 1 and {MaxPageSize}.");
    }
}
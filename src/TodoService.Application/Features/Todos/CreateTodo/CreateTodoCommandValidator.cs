using FluentValidation;
using TodoService.Domain.Entities;

namespace TodoService.Application.Features.Todos;

/// <summary>Edge validation for <see cref="CreateTodoCommand"/> (defense in depth alongside domain rules).</summary>
public sealed class CreateTodoCommandValidator : AbstractValidator<CreateTodoCommand>
{
    public CreateTodoCommandValidator()
    {
        RuleFor(x => x.Title)
            .Must(title => !string.IsNullOrWhiteSpace(title))
            .WithMessage("Title is required.")
            .MaximumLength(Todo.MaxTitleLength)
            .WithMessage($"Title must not exceed {Todo.MaxTitleLength} characters.");

        RuleFor(x => x.Description)
            .MaximumLength(Todo.MaxDescriptionLength)
            .WithMessage($"Description must not exceed {Todo.MaxDescriptionLength} characters.");
    }
}
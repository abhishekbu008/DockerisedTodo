using FluentValidation;
using TodoService.Domain.Entities;

namespace TodoService.Application.Features.Todos;

/// <summary>Edge validation for <see cref="UpdateTodoCommand"/>.</summary>
public sealed class UpdateTodoCommandValidator : AbstractValidator<UpdateTodoCommand>
{
    public UpdateTodoCommandValidator()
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
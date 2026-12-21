using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using TodoService.Application.Features.Todos;

namespace TodoService.Application;

/// <summary>
/// Application-layer composition. Hand-rolled use-case classes (no mediator library):
/// endpoints inject the specific handler they need — explicit, minimal and template-friendly.
/// </summary>
public static class ApplicationDependencyInjection
{
    public static IServiceCollection AddApplicationServices(this IServiceCollection services)
    {
        // Validators (vertical-slice edge validation).
        services.AddSingleton<IValidator<CreateTodoCommand>, CreateTodoCommandValidator>();
        services.AddSingleton<IValidator<UpdateTodoCommand>, UpdateTodoCommandValidator>();
        services.AddSingleton<IValidator<GetTodosQuery>, GetTodosQueryValidator>();

        // Use cases.
        services.AddScoped<CreateTodoHandler>();
        services.AddScoped<UpdateTodoHandler>();
        services.AddScoped<CompleteTodoHandler>();
        services.AddScoped<DeleteTodoHandler>();
        services.AddScoped<GetTodoByIdHandler>();
        services.AddScoped<GetTodosHandler>();

        return services;
    }
}
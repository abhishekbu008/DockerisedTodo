using FluentValidation;
using FluentValidation.Results;
using Microsoft.AspNetCore.Http.HttpResults;
using TodoService.Api.Authentication;
using TodoService.Application.Features.Todos;

namespace TodoService.Api.Endpoints;

/// <summary>
/// Todo REST API (Minimal APIs). Thin endpoints: bind/validate input, delegate to the
/// Application use case, shape the HTTP result. Domain/application exceptions are mapped
/// to ProblemDetails by the global exception handler.
/// </summary>
public static class TodoEndpoints
{
    public static IEndpointRouteBuilder MapTodoEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/todos")
            .WithTags("Todos")
            .RequireAuthorization();

        group.MapGet("/", GetTodos)
            .WithName("GetTodos")
            .RequireAuthorization(AuthorizationPolicies.TodosRead);

        group.MapGet("/{id:guid}", GetTodoById)
            .WithName("GetTodoById")
            .RequireAuthorization(AuthorizationPolicies.TodosRead);

        group.MapPost("/", CreateTodo)
            .WithName("CreateTodo")
            .RequireAuthorization(AuthorizationPolicies.TodosWrite);

        group.MapPut("/{id:guid}", UpdateTodo)
            .WithName("UpdateTodo")
            .RequireAuthorization(AuthorizationPolicies.TodosWrite);

        group.MapPatch("/{id:guid}/complete", CompleteTodo)
            .WithName("CompleteTodo")
            .RequireAuthorization(AuthorizationPolicies.TodosWrite);

        group.MapDelete("/{id:guid}", DeleteTodo)
            .WithName("DeleteTodo")
            .RequireAuthorization(AuthorizationPolicies.TodosAdmin);

        return app;
    }

    private static async Task<IResult> GetTodos(
        [AsParameters] GetTodosQuery query,
        IValidator<GetTodosQuery> validator,
        GetTodosHandler handler,
        CancellationToken cancellationToken)
    {
        var validationResult = await validator.ValidateAsync(query, cancellationToken);
        if (!validationResult.IsValid)
        {
            return TypedResults.ValidationProblem(ToErrorDictionary(validationResult));
        }

        return TypedResults.Ok(await handler.HandleAsync(query, cancellationToken));
    }

    private static async Task<IResult> GetTodoById(
        Guid id,
        GetTodoByIdHandler handler,
        CancellationToken cancellationToken)
        => TypedResults.Ok(await handler.HandleAsync(id, cancellationToken));

    private static async Task<IResult> CreateTodo(
        CreateTodoCommand command,
        IValidator<CreateTodoCommand> validator,
        CreateTodoHandler handler,
        HttpContext httpContext,
        CancellationToken cancellationToken)
    {
        var validationResult = await validator.ValidateAsync(command, cancellationToken);
        if (!validationResult.IsValid)
        {
            return TypedResults.ValidationProblem(ToErrorDictionary(validationResult));
        }

        var todo = await handler.HandleAsync(command, cancellationToken);
        var location = $"{httpContext.Request.Path.Value?.TrimEnd('/')}/{todo.Id}";

        return TypedResults.Created(location, todo);
    }

    private static async Task<IResult> UpdateTodo(
        Guid id,
        UpdateTodoCommand command,
        IValidator<UpdateTodoCommand> validator,
        UpdateTodoHandler handler,
        CancellationToken cancellationToken)
    {
        var validationResult = await validator.ValidateAsync(command, cancellationToken);
        if (!validationResult.IsValid)
        {
            return TypedResults.ValidationProblem(ToErrorDictionary(validationResult));
        }

        return TypedResults.Ok(await handler.HandleAsync(id, command, cancellationToken));
    }

    private static async Task<IResult> CompleteTodo(
        Guid id,
        CompleteTodoHandler handler,
        CancellationToken cancellationToken)
    {
        await handler.HandleAsync(id, cancellationToken);
        return Results.NoContent();
    }

    private static async Task<IResult> DeleteTodo(
        Guid id,
        DeleteTodoHandler handler,
        CancellationToken cancellationToken)
    {
        await handler.HandleAsync(id, cancellationToken);
        return Results.NoContent();
    }

    private static IDictionary<string, string[]> ToErrorDictionary(ValidationResult validationResult) =>
        validationResult.Errors
            .GroupBy(error => ToCamelCase(error.PropertyName))
            .ToDictionary(
                group => group.Key,
                group => group.Select(error => error.ErrorMessage).ToArray());

    /// <summary>
    /// Lowercases the first character so validation error keys match the API's
    /// camelCase JSON convention (e.g. FluentValidation's "Title" becomes "title").
    /// </summary>
    private static string ToCamelCase(string propertyName) =>
        string.IsNullOrEmpty(propertyName) || char.IsLower(propertyName[0])
            ? propertyName
            : char.ToLowerInvariant(propertyName[0]) + propertyName[1..];
}
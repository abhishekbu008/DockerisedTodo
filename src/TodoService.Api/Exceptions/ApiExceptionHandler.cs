using System.Text.Json;
using Microsoft.AspNetCore.Diagnostics;
using TodoService.Application.Exceptions;
using TodoService.Domain.Exceptions;

namespace TodoService.Api.Exceptions;

/// <summary>
/// Global exception handler mapping domain/application exceptions to RFC 9457 ProblemDetails.
/// Unhandled exceptions produce a generic 500 — internals are logged, never leaked to clients.
/// </summary>
public sealed class ApiExceptionHandler(ILogger<ApiExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        var (statusCode, title, detail) = exception switch
        {
            TodoNotFoundException notFound => (StatusCodes.Status404NotFound, "Todo not found", notFound.Message),
            DomainException domain => (StatusCodes.Status400BadRequest, "Domain rule violation", domain.Message),
            _ => (StatusCodes.Status500InternalServerError, "An unexpected error occurred",
                  "An unexpected error occurred. The error has been logged."),
        };

        if (statusCode >= StatusCodes.Status500InternalServerError)
        {
            logger.LogError(exception, "Unhandled exception while processing {Path}", httpContext.Request.Path);
        }
        else
        {
            logger.LogWarning(
                exception,
                "Request {Path} failed with {StatusCode}: {Message}",
                httpContext.Request.Path,
                statusCode,
                exception.Message);
        }

        // RFC 9457 problem+json payload (same shape ProblemDetails serializes to).
        var problem = new
        {
            type = $"https://httpstatuses.com/{statusCode}",
            title,
            status = statusCode,
            detail,
            instance = httpContext.Request.Path.ToString(),
        };

        httpContext.Response.StatusCode = statusCode;
        httpContext.Response.ContentType = "application/problem+json; charset=utf-8";

        // Serialize explicitly: WriteAsJsonAsync would normalize the content type
        // back to application/json, dropping the problem+json media type.
        await httpContext.Response.WriteAsync(JsonSerializer.Serialize(problem), cancellationToken);
        return true;
    }
}
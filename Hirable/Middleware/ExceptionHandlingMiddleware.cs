using FluentValidation;
using Hirable.Application.Common.Exceptions;
using Microsoft.AspNetCore.Mvc;
using System.Text.Json;

namespace Hirable.Middleware;

/// <summary>
/// Global exception handling middleware.
/// Catches known domain and infrastructure exceptions and maps them to
/// RFC 7807 ProblemDetails responses, keeping controllers clean.
/// </summary>
public sealed class ExceptionHandlingMiddleware(
    RequestDelegate next,
    ILogger<ExceptionHandlingMiddleware> logger,
    IHostEnvironment env)
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Unhandled exception for {Method} {Path}",
                context.Request.Method, context.Request.Path);

            await HandleExceptionAsync(context, ex);
        }
    }

    private async Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        var (statusCode, title, errors) = MapException(exception);

        context.Response.ContentType = "application/problem+json";
        context.Response.StatusCode = statusCode;

        var problem = new ProblemDetails
        {
            Status = statusCode,
            Title = title,
            Instance = context.Request.Path,
        };

        // Attach validation errors as extensions
        if (errors is not null)
            problem.Extensions["errors"] = errors;

        // Expose inner details only in development
        if (env.IsDevelopment() && exception.InnerException is not null)
            problem.Extensions["innerException"] = exception.InnerException.Message;

        var json = JsonSerializer.Serialize(problem, JsonOptions);
        await context.Response.WriteAsync(json);
    }

    private static (int StatusCode, string Title, object? Errors) MapException(Exception exception)
        => exception switch
        {
            // FluentValidation — 400 Bad Request with per-field errors
            ValidationException ve => (
                StatusCodes.Status400BadRequest,
                "Validation failed.",
                ve.Errors
                    .GroupBy(e => e.PropertyName)
                    .ToDictionary(
                        g => g.Key,
                        g => g.Select(e => e.ErrorMessage).ToArray())),

            // Domain business rule violated (duplicate email, identity errors) — 409 Conflict
            BusinessRuleException => (
                StatusCodes.Status409Conflict,
                exception.Message,
                null),

            // Resource not found — 404
            NotFoundException => (
                StatusCodes.Status404NotFound,
                exception.Message,
                null),

            // Unauthenticated / bad credentials — 401
            UnauthorizedAccessException => (
                StatusCodes.Status401Unauthorized,
                exception.Message,
                null),

            // Authorised but not permitted — 403
            ForbiddenException => (
                StatusCodes.Status403Forbidden,
                exception.Message,
                null),

            // Everything else — 500 Internal Server Error
            _ => (
                StatusCodes.Status500InternalServerError,
                "An unexpected error occurred. Please try again later.",
                null)
        };
}

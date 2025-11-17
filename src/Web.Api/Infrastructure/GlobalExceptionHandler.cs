using FluentValidation;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace Web.Api.Infrastructure;

internal sealed class GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger)
    : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        logger.LogError(
            exception,
            "Unhandled exception occurred: {ExceptionType} - {ExceptionMessage}",
            exception.GetType().Name,
            exception.Message);

        ProblemDetails problemDetails = CreateProblemDetails(exception);

        httpContext.Response.StatusCode = problemDetails.Status!.Value;

        await httpContext.Response.WriteAsJsonAsync(problemDetails, cancellationToken);

        return true;
    }

    private static ProblemDetails CreateProblemDetails(Exception exception)
    {
        (int status, string title, string type) = exception switch
        {
            ValidationException => (
                StatusCodes.Status400BadRequest,
                "Validation Error",
                "https://datatracker.ietf.org/doc/html/rfc7231#section-6.5.1"
            ),
            UnauthorizedAccessException => (
                StatusCodes.Status401Unauthorized,
                "Unauthorized",
                "https://datatracker.ietf.org/doc/html/rfc7235#section-3.1"
            ),
            KeyNotFoundException => (
                StatusCodes.Status404NotFound,
                "Not Found",
                "https://datatracker.ietf.org/doc/html/rfc7231#section-6.5.4"
            ),
            _ => (
                StatusCodes.Status500InternalServerError,
                "Server Error",
                "https://datatracker.ietf.org/doc/html/rfc7231#section-6.6.1"
            )
        };

        ProblemDetails problemDetails = new()
        {
            Status = status,
            Title = title,
            Type = type,
            Detail = exception.Message
        };

        if (exception is ValidationException validationException)
        {
            problemDetails.Extensions["errors"] = validationException.Errors
                .GroupBy(e => e.PropertyName)
                .ToDictionary(
                    g => g.Key,
                    g => g.Select(e => e.ErrorMessage).ToArray());
        }

        return problemDetails;
    }
}

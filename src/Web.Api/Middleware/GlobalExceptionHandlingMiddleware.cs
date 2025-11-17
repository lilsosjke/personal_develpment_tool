using System.Net;
using System.Text.Json;
using FluentValidation;

namespace Web.Api.Middleware;

/// <summary>
/// Middleware for handling unhandled exceptions globally across the application.
/// Maps exceptions to appropriate HTTP status codes and returns structured error responses.
/// </summary>
public sealed class GlobalExceptionHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<GlobalExceptionHandlingMiddleware> _logger;

    public GlobalExceptionHandlingMiddleware(
        RequestDelegate next,
        ILogger<GlobalExceptionHandlingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "An unhandled exception occurred. Exception Type: {ExceptionType}, Message: {Message}",
                ex.GetType().Name,
                ex.Message);

            await HandleExceptionAsync(context, ex);
        }
    }

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    private static Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        context.Response.ContentType = "application/json";

        (HttpStatusCode statusCode, object errorResponse) = MapExceptionToResponse(exception);

        context.Response.StatusCode = (int)statusCode;

        return context.Response.WriteAsync(
            JsonSerializer.Serialize(errorResponse, JsonOptions));
    }

    private static (HttpStatusCode StatusCode, object ErrorResponse) MapExceptionToResponse(Exception exception)
    {
        return exception switch
        {
            ValidationException validationException => (
                HttpStatusCode.BadRequest,
                new
                {
                    error = "Validation failed",
                    statusCode = (int)HttpStatusCode.BadRequest,
                    errors = validationException.Errors
                        .GroupBy(e => e.PropertyName)
                        .ToDictionary(
                            g => g.Key,
                            g => g.Select(e => e.ErrorMessage).ToArray())
                }
            ),
            UnauthorizedAccessException => (
                HttpStatusCode.Unauthorized,
                new
                {
                    error = "Unauthorized access",
                    statusCode = (int)HttpStatusCode.Unauthorized,
                    message = exception.Message
                }
            ),
            KeyNotFoundException => (
                HttpStatusCode.NotFound,
                new
                {
                    error = "Resource not found",
                    statusCode = (int)HttpStatusCode.NotFound,
                    message = exception.Message
                }
            ),
            _ => (
                HttpStatusCode.InternalServerError,
                new
                {
                    error = "An internal server error occurred",
                    statusCode = (int)HttpStatusCode.InternalServerError,
                    message = "An unexpected error occurred. Please try again later."
                }
            )
        };
    }
}

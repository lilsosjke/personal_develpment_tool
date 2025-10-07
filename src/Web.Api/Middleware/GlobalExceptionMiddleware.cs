using System.Net;
using System.Text.Json;
using Domain.Assessments;
using Microsoft.AspNetCore.Mvc;
using SharedKernel;

namespace Web.Api.Middleware;

public sealed class GlobalExceptionMiddleware(RequestDelegate next, ILogger<GlobalExceptionMiddleware> logger)
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true
    };

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "An unhandled exception occurred while processing the request");

            await HandleExceptionAsync(context, exception);
        }
    }

    private static async Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        var (statusCode, error) = MapExceptionToError(exception);

        context.Response.StatusCode = (int)statusCode;
        context.Response.ContentType = "application/json";

        var problemDetails = new ProblemDetails
        {
            Title = error.Code,
            Detail = error.Description,
            Status = (int)statusCode,
            Instance = context.Request.Path,
            Type = GetProblemType(error.Type)
        };

        // Add additional context for specific error types
        AddErrorContext(problemDetails, exception, error);

        var json = JsonSerializer.Serialize(problemDetails, JsonOptions);
        await context.Response.WriteAsync(json);
    }

    private static (HttpStatusCode StatusCode, Error Error) MapExceptionToError(Exception exception)
    {
        return exception switch
        {
            // Assessment-specific exceptions
            InvalidOperationException invalidOp when invalidOp.Message.Contains("assessment") =>
                (HttpStatusCode.BadRequest, AssessmentErrors.InvalidStatus(AssessmentStatus.Pending, AssessmentStatus.InProgress)),

            InvalidOperationException invalidOp when invalidOp.Message.Contains("conversation") =>
                (HttpStatusCode.BadRequest, ChatbotErrors.ConversationFlowError),

            ArgumentException argEx when argEx.Message.Contains("category") =>
                (HttpStatusCode.BadRequest, ChatbotErrors.UnknownQuestionCategory(argEx.ParamName ?? "unknown")),

            TimeoutException =>
                (HttpStatusCode.RequestTimeout, ChatbotErrors.ConversationTimeout),

            // AI Analysis exceptions
            InvalidOperationException invalidOp when invalidOp.Message.Contains("analysis") =>
                (HttpStatusCode.ServiceUnavailable, AIAnalysisErrors.AnalysisServiceUnavailable),

            ArgumentException argEx when argEx.Message.Contains("confidence") =>
                (HttpStatusCode.BadRequest, AIAnalysisErrors.InvalidConfidenceLevel(0)),

            ArgumentException argEx when argEx.Message.Contains("mood") =>
                (HttpStatusCode.BadRequest, AIAnalysisErrors.InvalidMoodScore(0)),

            // Validation exceptions
            ArgumentNullException =>
                (HttpStatusCode.BadRequest, Error.Failure("Validation.Null", "A required value was not provided")),

            ArgumentException argEx =>
                (HttpStatusCode.BadRequest, Error.Failure("Validation.Invalid", argEx.Message)),

            // Database exceptions
            InvalidOperationException invalidOp when invalidOp.Message.Contains("Sequence contains no elements") =>
                (HttpStatusCode.NotFound, Error.NotFound("Resource.NotFound", "The requested resource was not found")),

            // Timeout exceptions
            TaskCanceledException =>
                (HttpStatusCode.RequestTimeout, Error.Problem("Request.Timeout", "The request timed out")),

            OperationCanceledException =>
                (HttpStatusCode.RequestTimeout, Error.Problem("Request.Cancelled", "The request was cancelled")),

            // Generic exceptions
            UnauthorizedAccessException =>
                (HttpStatusCode.Unauthorized, Error.Problem("Auth.Unauthorized", "Access denied")),

            NotImplementedException =>
                (HttpStatusCode.NotImplemented, Error.Problem("Feature.NotImplemented", "This feature is not yet implemented")),

            // Default case
            _ => (HttpStatusCode.InternalServerError, Error.Problem("Server.InternalError", "An internal server error occurred"))
        };
    }

    private static string GetProblemType(ErrorType errorType)
    {
        return errorType switch
        {
            ErrorType.Validation => "https://tools.ietf.org/html/rfc7231#section-6.5.1",
            ErrorType.NotFound => "https://tools.ietf.org/html/rfc7231#section-6.5.4",
            ErrorType.Conflict => "https://tools.ietf.org/html/rfc7231#section-6.5.8",
            ErrorType.Problem => "https://tools.ietf.org/html/rfc7231#section-6.6.1",
            _ => "https://tools.ietf.org/html/rfc7231#section-6.6.1"
        };
    }

    private static void AddErrorContext(ProblemDetails problemDetails, Exception exception, Error error)
    {
        // Add correlation ID for tracking
        problemDetails.Extensions["correlationId"] = Guid.NewGuid().ToString();
        problemDetails.Extensions["timestamp"] = DateTime.UtcNow;

        // Add specific context based on error type
        switch (error.Code)
        {
            case var code when code.StartsWith("Assessments."):
                problemDetails.Extensions["domain"] = "assessments";
                break;
            case var code when code.StartsWith("Chatbot."):
                problemDetails.Extensions["domain"] = "chatbot";
                break;
            case var code when code.StartsWith("AIAnalysis."):
                problemDetails.Extensions["domain"] = "ai-analysis";
                break;
        }

        // Add retry information for transient errors
        if (IsTransientError(error))
        {
            problemDetails.Extensions["retryable"] = true;
            problemDetails.Extensions["retryAfter"] = 30; // seconds
        }

        // Add help links for common errors
        AddHelpLinks(problemDetails, error);
    }

    private static bool IsTransientError(Error error)
    {
        return error.Code switch
        {
            "AIAnalysis.ServiceUnavailable" => true,
            "AIAnalysis.Timeout" => true,
            "Request.Timeout" => true,
            "Server.InternalError" => true,
            _ => false
        };
    }

    private static void AddHelpLinks(ProblemDetails problemDetails, Error error)
    {
        var helpLinks = error.Code switch
        {
            "Assessments.NotFound" => "Check that the assessment ID is correct and belongs to the authenticated user",
            "Assessments.InvalidStatus" => "Ensure the assessment is in the correct state for this operation",
            "Chatbot.MessageTooLong" => "Message content must be 2000 characters or less",
            "Chatbot.ConversationTimeout" => "The conversation has been inactive too long. Start a new assessment",
            "AIAnalysis.InsufficientData" => "Complete more of the assessment conversation before requesting analysis",
            _ => null
        };

        if (helpLinks != null)
        {
            problemDetails.Extensions["help"] = helpLinks;
        }
    }
}
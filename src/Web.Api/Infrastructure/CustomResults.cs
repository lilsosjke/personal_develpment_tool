using SharedKernel;

namespace Web.Api.Infrastructure;

public static class CustomResults
{
    public static IResult Problem(Result result)
    {
        if (result.IsSuccess)
        {
            throw new InvalidOperationException();
        }

        return Results.Problem(
            title: GetTitle(result.Error),
            detail: GetDetail(result.Error),
            type: GetType(result.Error.Type),
            statusCode: GetStatusCode(result.Error),
            extensions: GetExtensions(result));

        static string GetTitle(Error error) =>
            error.Type switch
            {
                ErrorType.Validation => error.Code,
                ErrorType.Problem => error.Code,
                ErrorType.NotFound => error.Code,
                ErrorType.Conflict => error.Code,
                _ => "Server failure"
            };

        static string GetDetail(Error error) =>
            error.Type switch
            {
                ErrorType.Validation => error.Description,
                ErrorType.Problem => error.Description,
                ErrorType.NotFound => error.Description,
                ErrorType.Conflict => error.Description,
                _ => "An unexpected error occurred"
            };

        static string GetType(ErrorType errorType) =>
            errorType switch
            {
                ErrorType.Validation => "https://tools.ietf.org/html/rfc7231#section-6.5.1",
                ErrorType.Problem => "https://tools.ietf.org/html/rfc7231#section-6.5.1",
                ErrorType.NotFound => "https://tools.ietf.org/html/rfc7231#section-6.5.4",
                ErrorType.Conflict => "https://tools.ietf.org/html/rfc7231#section-6.5.8",
                _ => "https://tools.ietf.org/html/rfc7231#section-6.6.1"
            };

        static int GetStatusCode(Error error)
        {
            // Use assessment-specific status code mapping if available
            var statusCode = AssessmentErrorMapping.GetStatusCode(error);
            return (int)statusCode;
        }

        static Dictionary<string, object?>? GetExtensions(Result result)
        {
            var extensions = new Dictionary<string, object?>();

            // Add correlation ID for tracking
            extensions["correlationId"] = Guid.NewGuid().ToString();
            extensions["timestamp"] = DateTime.UtcNow;

            // Add validation errors if present
            if (result.Error is ValidationError validationError)
            {
                extensions["errors"] = validationError.Errors;
            }

            // Add retry information for assessment errors
            if (AssessmentErrorMapping.IsRetryable(result.Error))
            {
                extensions["retryable"] = true;
                var retryDelay = AssessmentErrorMapping.GetRetryDelay(result.Error);
                if (retryDelay.HasValue)
                {
                    extensions["retryAfter"] = (int)retryDelay.Value.TotalSeconds;
                }
            }

            // Add user-friendly message for assessment errors
            var userFriendlyMessage = AssessmentErrorMapping.GetUserFriendlyMessage(result.Error);
            if (userFriendlyMessage != result.Error.Description)
            {
                extensions["userMessage"] = userFriendlyMessage;
            }

            // Add domain context
            if (result.Error.Code.StartsWith("Assessments.") ||
                result.Error.Code.StartsWith("Chatbot.") ||
                result.Error.Code.StartsWith("AIAnalysis."))
            {
                extensions["domain"] = "assessments";
            }

            return extensions.Count > 0 ? extensions : null;
        }
    }
}

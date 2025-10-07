using System.Net;
using Domain.Assessments;
using SharedKernel;

namespace Web.Api.Infrastructure;

public static class AssessmentErrorMapping
{
    private static readonly Dictionary<string, HttpStatusCode> ErrorStatusMap = new()
    {
        // Assessment Errors
        ["Assessments.NotFound"] = HttpStatusCode.NotFound,
        ["Assessments.AlreadyExists"] = HttpStatusCode.Conflict,
        ["Assessments.InvalidStatus"] = HttpStatusCode.BadRequest,
        ["Assessments.Expired"] = HttpStatusCode.Gone,
        ["Assessments.NotInProgress"] = HttpStatusCode.BadRequest,
        ["Assessments.MessageSequenceInvalid"] = HttpStatusCode.BadRequest,
        ["Assessments.ConversationNotComplete"] = HttpStatusCode.BadRequest,
        ["Assessments.NoUserResponses"] = HttpStatusCode.BadRequest,
        ["Assessments.WeekStartDateInFuture"] = HttpStatusCode.BadRequest,
        ["Assessments.WeekStartDateTooOld"] = HttpStatusCode.BadRequest,

        // Chatbot Errors
        ["Chatbot.MessageContentEmpty"] = HttpStatusCode.BadRequest,
        ["Chatbot.MessageTooLong"] = HttpStatusCode.BadRequest,
        ["Chatbot.InvalidMessageType"] = HttpStatusCode.BadRequest,
        ["Chatbot.ConversationFlowError"] = HttpStatusCode.InternalServerError,
        ["Chatbot.QuestionGenerationFailed"] = HttpStatusCode.InternalServerError,
        ["Chatbot.ResponseValidationFailed"] = HttpStatusCode.BadRequest,
        ["Chatbot.UnknownQuestionCategory"] = HttpStatusCode.BadRequest,
        ["Chatbot.ConversationStateInvalid"] = HttpStatusCode.BadRequest,
        ["Chatbot.MaxMessagesExceeded"] = HttpStatusCode.BadRequest,
        ["Chatbot.ConversationTimeout"] = HttpStatusCode.RequestTimeout,

        // AI Analysis Errors
        ["AIAnalysis.ServiceUnavailable"] = HttpStatusCode.ServiceUnavailable,
        ["AIAnalysis.InsufficientData"] = HttpStatusCode.BadRequest,
        ["AIAnalysis.SentimentAnalysisFailed"] = HttpStatusCode.InternalServerError,
        ["AIAnalysis.ThemeExtractionFailed"] = HttpStatusCode.InternalServerError,
        ["AIAnalysis.MoodScoreCalculationFailed"] = HttpStatusCode.InternalServerError,
        ["AIAnalysis.ChallengeCategorizationFailed"] = HttpStatusCode.InternalServerError,
        ["AIAnalysis.AdviceGenerationFailed"] = HttpStatusCode.InternalServerError,
        ["AIAnalysis.Timeout"] = HttpStatusCode.RequestTimeout,
        ["AIAnalysis.InvalidConfidenceLevel"] = HttpStatusCode.BadRequest,
        ["AIAnalysis.InvalidMoodScore"] = HttpStatusCode.BadRequest,
        ["AIAnalysis.InvalidSeverityScore"] = HttpStatusCode.BadRequest,
        ["AIAnalysis.ModelLoadingFailed"] = HttpStatusCode.InternalServerError,
        ["AIAnalysis.TextProcessingFailed"] = HttpStatusCode.InternalServerError,

        // General Errors
        ["Validation.General"] = HttpStatusCode.BadRequest,
        ["General.Null"] = HttpStatusCode.BadRequest
    };

    public static HttpStatusCode GetStatusCode(Error error)
    {
        return ErrorStatusMap.TryGetValue(error.Code, out var statusCode)
            ? statusCode
            : GetDefaultStatusCode(error.Type);
    }

    public static HttpStatusCode GetDefaultStatusCode(ErrorType errorType)
    {
        return errorType switch
        {
            ErrorType.Validation => HttpStatusCode.BadRequest,
            ErrorType.NotFound => HttpStatusCode.NotFound,
            ErrorType.Conflict => HttpStatusCode.Conflict,
            ErrorType.Problem => HttpStatusCode.InternalServerError,
            ErrorType.Failure => HttpStatusCode.BadRequest,
            _ => HttpStatusCode.InternalServerError
        };
    }

    public static bool IsRetryable(Error error)
    {
        return error.Code switch
        {
            "AIAnalysis.ServiceUnavailable" => true,
            "AIAnalysis.Timeout" => true,
            "Chatbot.ConversationTimeout" => false, // Don't retry timeouts
            "AIAnalysis.ModelLoadingFailed" => true,
            _ when error.Type == ErrorType.Problem => true,
            _ => false
        };
    }

    public static TimeSpan? GetRetryDelay(Error error)
    {
        return error.Code switch
        {
            "AIAnalysis.ServiceUnavailable" => TimeSpan.FromSeconds(30),
            "AIAnalysis.Timeout" => TimeSpan.FromSeconds(60),
            "AIAnalysis.ModelLoadingFailed" => TimeSpan.FromMinutes(2),
            _ => null
        };
    }

    public static string GetUserFriendlyMessage(Error error)
    {
        return error.Code switch
        {
            "Assessments.NotFound" => "The assessment you're looking for doesn't exist or you don't have access to it.",
            "Assessments.AlreadyExists" => "You already have an assessment for this week. Complete the existing one first.",
            "Assessments.Expired" => "This assessment has expired. Please start a new one.",
            "Chatbot.MessageTooLong" => "Your message is too long. Please keep it under 2000 characters.",
            "Chatbot.ConversationTimeout" => "Your conversation has timed out due to inactivity. Please start a new assessment.",
            "AIAnalysis.ServiceUnavailable" => "Our analysis service is temporarily unavailable. Please try again in a few minutes.",
            "AIAnalysis.InsufficientData" => "Please complete more of the conversation before requesting analysis.",
            _ => error.Description
        };
    }
}
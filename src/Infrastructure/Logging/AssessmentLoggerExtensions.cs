using Microsoft.Extensions.Logging;

namespace Infrastructure.Logging;

public static class AssessmentLoggerExtensions
{
    // Assessment Events
    private static readonly Action<ILogger, Guid, Guid, DateTime, Exception?> _assessmentStarted =
        LoggerMessage.Define<Guid, Guid, DateTime>(
            LogLevel.Information,
            new EventId(1001, "AssessmentStarted"),
            "Assessment {AssessmentId} started for user {UserId} for week {WeekStartDate}");

    private static readonly Action<ILogger, Guid, Guid, Exception?> _assessmentCompleted =
        LoggerMessage.Define<Guid, Guid>(
            LogLevel.Information,
            new EventId(1002, "AssessmentCompleted"),
            "Assessment {AssessmentId} completed for user {UserId}");

    private static readonly Action<ILogger, Guid, Guid, Exception?> _assessmentExpired =
        LoggerMessage.Define<Guid, Guid>(
            LogLevel.Warning,
            new EventId(1003, "AssessmentExpired"),
            "Assessment {AssessmentId} expired for user {UserId}");

    // Conversation Events
    private static readonly Action<ILogger, Guid, Guid, string, Exception?> _messageReceived =
        LoggerMessage.Define<Guid, Guid, string>(
            LogLevel.Debug,
            new EventId(2001, "MessageReceived"),
            "Message received for assessment {AssessmentId} from user {UserId}: {MessagePreview}");

    private static readonly Action<ILogger, Guid, string, Exception?> _botResponseGenerated =
        LoggerMessage.Define<Guid, string>(
            LogLevel.Debug,
            new EventId(2002, "BotResponseGenerated"),
            "Bot response generated for assessment {AssessmentId}: {ResponsePreview}");

    private static readonly Action<ILogger, Guid, int, Exception?> _conversationProgressUpdated =
        LoggerMessage.Define<Guid, int>(
            LogLevel.Debug,
            new EventId(2003, "ConversationProgressUpdated"),
            "Conversation progress updated for assessment {AssessmentId}: {Progress}%");

    // AI Analysis Events
    private static readonly Action<ILogger, Guid, double, double, Exception?> _analysisCompleted =
        LoggerMessage.Define<Guid, double, double>(
            LogLevel.Information,
            new EventId(3001, "AnalysisCompleted"),
            "AI analysis completed for assessment {AssessmentId}: MoodScore={MoodScore}, Confidence={Confidence}");

    private static readonly Action<ILogger, Guid, int, Exception?> _adviceGenerated =
        LoggerMessage.Define<Guid, int>(
            LogLevel.Information,
            new EventId(3002, "AdviceGenerated"),
            "Generated {AdviceCount} advice items for assessment {AssessmentId}");

    private static readonly Action<ILogger, Guid, Exception?> _analysisRetried =
        LoggerMessage.Define<Guid>(
            LogLevel.Warning,
            new EventId(3003, "AnalysisRetried"),
            "Retrying AI analysis for assessment {AssessmentId}");

    // Advice Events
    private static readonly Action<ILogger, Guid, Guid, string, Exception?> _adviceStatusUpdated =
        LoggerMessage.Define<Guid, Guid, string>(
            LogLevel.Information,
            new EventId(4001, "AdviceStatusUpdated"),
            "Advice {AdviceId} status updated to {Status} for user {UserId}");

    private static readonly Action<ILogger, Guid, Exception?> _adviceExpired =
        LoggerMessage.Define<Guid>(
            LogLevel.Warning,
            new EventId(4002, "AdviceExpired"),
            "Advice {AdviceId} has expired");

    // Performance Events
    private static readonly Action<ILogger, string, long, Exception?> _slowOperation =
        LoggerMessage.Define<string, long>(
            LogLevel.Warning,
            new EventId(5001, "SlowOperation"),
            "Slow operation detected: {Operation} took {Duration}ms");

    private static readonly Action<ILogger, Guid, long, Exception?> _analysisPerformance =
        LoggerMessage.Define<Guid, long>(
            LogLevel.Information,
            new EventId(5002, "AnalysisPerformance"),
            "AI analysis for assessment {AssessmentId} completed in {Duration}ms");

    // Assessment Events
    public static void AssessmentStarted(this ILogger logger, Guid assessmentId, Guid userId, DateTime weekStartDate)
        => _assessmentStarted(logger, assessmentId, userId, weekStartDate, null);

    public static void AssessmentCompleted(this ILogger logger, Guid assessmentId, Guid userId)
        => _assessmentCompleted(logger, assessmentId, userId, null);

    public static void AssessmentExpired(this ILogger logger, Guid assessmentId, Guid userId)
        => _assessmentExpired(logger, assessmentId, userId, null);

    // Conversation Events
    public static void MessageReceived(this ILogger logger, Guid assessmentId, Guid userId, string message)
    {
        var preview = message.Length > 50 ? message[..50] + "..." : message;
        _messageReceived(logger, assessmentId, userId, preview, null);
    }

    public static void BotResponseGenerated(this ILogger logger, Guid assessmentId, string response)
    {
        var preview = response.Length > 50 ? response[..50] + "..." : response;
        _botResponseGenerated(logger, assessmentId, preview, null);
    }

    public static void ConversationProgressUpdated(this ILogger logger, Guid assessmentId, int progress)
        => _conversationProgressUpdated(logger, assessmentId, progress, null);

    // AI Analysis Events
    public static void AnalysisCompleted(this ILogger logger, Guid assessmentId, double moodScore, double confidence)
        => _analysisCompleted(logger, assessmentId, moodScore, confidence, null);

    public static void AdviceGenerated(this ILogger logger, Guid assessmentId, int adviceCount)
        => _adviceGenerated(logger, assessmentId, adviceCount, null);

    public static void AnalysisRetried(this ILogger logger, Guid assessmentId)
        => _analysisRetried(logger, assessmentId, null);

    // Advice Events
    public static void AdviceStatusUpdated(this ILogger logger, Guid adviceId, Guid userId, string status)
        => _adviceStatusUpdated(logger, adviceId, userId, status, null);

    public static void AdviceExpired(this ILogger logger, Guid adviceId)
        => _adviceExpired(logger, adviceId, null);

    // Performance Events
    public static void SlowOperation(this ILogger logger, string operation, long durationMs)
        => _slowOperation(logger, operation, durationMs, null);

    public static void AnalysisPerformance(this ILogger logger, Guid assessmentId, long durationMs)
        => _analysisPerformance(logger, assessmentId, durationMs, null);
}
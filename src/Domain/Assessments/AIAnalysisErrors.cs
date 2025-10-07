using SharedKernel;

namespace Domain.Assessments;

public static class AIAnalysisErrors
{
    public static readonly Error AnalysisServiceUnavailable = Error.Problem(
        "AIAnalysis.ServiceUnavailable",
        "AI analysis service is currently unavailable");

    public static readonly Error InsufficientDataForAnalysis = Error.Problem(
        "AIAnalysis.InsufficientData",
        "Insufficient data provided for meaningful analysis");

    public static readonly Error SentimentAnalysisFailed = Error.Problem(
        "AIAnalysis.SentimentAnalysisFailed",
        "Failed to perform sentiment analysis on the provided text");

    public static readonly Error ThemeExtractionFailed = Error.Problem(
        "AIAnalysis.ThemeExtractionFailed",
        "Failed to extract themes from the conversation");

    public static readonly Error MoodScoreCalculationFailed = Error.Problem(
        "AIAnalysis.MoodScoreCalculationFailed",
        "Failed to calculate mood score from responses");

    public static readonly Error ChallengeCategorizationFailed = Error.Problem(
        "AIAnalysis.ChallengeCategorizationFailed",
        "Failed to categorize identified challenges");

    public static readonly Error AdviceGenerationFailed = Error.Problem(
        "AIAnalysis.AdviceGenerationFailed",
        "Failed to generate personalized advice");

    public static readonly Error AnalysisTimeout = Error.Problem(
        "AIAnalysis.Timeout",
        "AI analysis operation timed out");

    public static Error InvalidConfidenceLevel(double confidence) => Error.Problem(
        "AIAnalysis.InvalidConfidenceLevel",
        $"Confidence level {confidence} is outside valid range [0, 1]");

    public static Error InvalidMoodScore(double moodScore) => Error.Problem(
        "AIAnalysis.InvalidMoodScore",
        $"Mood score {moodScore} is outside valid range [1, 10]");

    public static Error InvalidSeverityScore(double severity) => Error.Problem(
        "AIAnalysis.InvalidSeverityScore",
        $"Severity score {severity} is outside valid range [0, 1]");

    public static readonly Error ModelLoadingFailed = Error.Problem(
        "AIAnalysis.ModelLoadingFailed",
        "Failed to load the AI analysis model");

    public static readonly Error TextProcessingFailed = Error.Problem(
        "AIAnalysis.TextProcessingFailed",
        "Failed to process text for analysis");
}
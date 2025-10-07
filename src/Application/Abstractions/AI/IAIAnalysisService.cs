using Domain.Assessments;

namespace Application.Abstractions.AI;

public interface IAIAnalysisService
{
    /// <summary>
    /// Analyzes conversation messages to extract insights and generate assessment analysis
    /// </summary>
    Task<AssessmentAnalysis> AnalyzeResponsesAsync(
        List<ConversationMessage> messages,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Generates personalized advice based on assessment analysis
    /// </summary>
    Task<List<GeneratedAdvice>> GenerateAdviceAsync(
        AssessmentAnalysis analysis,
        Guid assessmentId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Calculates mood score from text content
    /// </summary>
    Task<double> CalculateMoodScoreAsync(
        string text,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Extracts key themes from conversation text
    /// </summary>
    Task<List<string>> ExtractThemesAsync(
        string text,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Performs sentiment analysis on text
    /// </summary>
    Task<SentimentAnalysis> AnalyzeSentimentAsync(
        string text,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Identifies and categorizes challenges from user responses
    /// </summary>
    Task<List<IdentifiedChallenge>> IdentifyChallengesAsync(
        string text,
        CancellationToken cancellationToken = default);
}
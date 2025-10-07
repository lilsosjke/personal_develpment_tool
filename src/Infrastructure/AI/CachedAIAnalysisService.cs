using Application.Abstractions.AI;
using Application.Abstractions.Caching;
using Domain.Assessments;
using Microsoft.Extensions.Logging;
using System.Security.Cryptography;
using System.Text;

namespace Infrastructure.AI;

/// <summary>
/// Decorator for AIAnalysisService that adds caching capabilities
/// </summary>
public class CachedAIAnalysisService : IAIAnalysisService
{
    private readonly IAIAnalysisService _innerService;
    private readonly ICacheService _cacheService;
    private readonly ILogger<CachedAIAnalysisService> _logger;

    // Cache expiration times
    private static readonly TimeSpan AnalysisResultsCacheExpiration = TimeSpan.FromHours(24);
    private static readonly TimeSpan MoodScoreCacheExpiration = TimeSpan.FromHours(12);
    private static readonly TimeSpan ThemesCacheExpiration = TimeSpan.FromHours(6);
    private static readonly TimeSpan SentimentCacheExpiration = TimeSpan.FromHours(12);
    private static readonly TimeSpan ChallengesCacheExpiration = TimeSpan.FromHours(6);
    private static readonly TimeSpan AdviceCacheExpiration = TimeSpan.FromHours(2);

    public CachedAIAnalysisService(
        IAIAnalysisService innerService,
        ICacheService cacheService,
        ILogger<CachedAIAnalysisService> logger)
    {
        _innerService = innerService;
        _cacheService = cacheService;
        _logger = logger;
    }

    public async Task<AssessmentAnalysis> AnalyzeResponsesAsync(
        List<ConversationMessage> messages,
        CancellationToken cancellationToken = default)
    {
        var cacheKey = GenerateAnalysisCacheKey(messages);

        return await _cacheService.GetOrSetAsync(
            cacheKey,
            () => _innerService.AnalyzeResponsesAsync(messages, cancellationToken),
            AnalysisResultsCacheExpiration,
            cancellationToken);
    }

    public async Task<List<GeneratedAdvice>> GenerateAdviceAsync(
        AssessmentAnalysis analysis,
        Guid assessmentId,
        CancellationToken cancellationToken = default)
    {
        var cacheKey = GenerateAdviceCacheKey(analysis, assessmentId);

        return await _cacheService.GetOrSetAsync(
            cacheKey,
            () => _innerService.GenerateAdviceAsync(analysis, assessmentId, cancellationToken),
            AdviceCacheExpiration,
            cancellationToken);
    }

    public async Task<double> CalculateMoodScoreAsync(string text, CancellationToken cancellationToken = default)
    {
        var cacheKey = GenerateTextCacheKey("mood", text);

        var cachedResult = await _cacheService.GetAsync<MoodScoreResult>(cacheKey, cancellationToken);
        if (cachedResult != null)
        {
            return cachedResult.Score;
        }

        var score = await _innerService.CalculateMoodScoreAsync(text, cancellationToken);
        await _cacheService.SetAsync(cacheKey, new MoodScoreResult { Score = score }, MoodScoreCacheExpiration, cancellationToken);

        return score;
    }

    public async Task<List<string>> ExtractThemesAsync(string text, CancellationToken cancellationToken = default)
    {
        var cacheKey = GenerateTextCacheKey("themes", text);

        return await _cacheService.GetOrSetAsync(
            cacheKey,
            () => _innerService.ExtractThemesAsync(text, cancellationToken),
            ThemesCacheExpiration,
            cancellationToken);
    }

    public async Task<SentimentAnalysis> AnalyzeSentimentAsync(string text, CancellationToken cancellationToken = default)
    {
        var cacheKey = GenerateTextCacheKey("sentiment", text);

        return await _cacheService.GetOrSetAsync(
            cacheKey,
            () => _innerService.AnalyzeSentimentAsync(text, cancellationToken),
            SentimentCacheExpiration,
            cancellationToken);
    }

    public async Task<List<IdentifiedChallenge>> IdentifyChallengesAsync(string text, CancellationToken cancellationToken = default)
    {
        var cacheKey = GenerateTextCacheKey("challenges", text);

        return await _cacheService.GetOrSetAsync(
            cacheKey,
            () => _innerService.IdentifyChallengesAsync(text, cancellationToken),
            ChallengesCacheExpiration,
            cancellationToken);
    }

    private static string GenerateAnalysisCacheKey(List<ConversationMessage> messages)
    {
        var userMessages = messages
            .Where(m => m.IsUserResponse())
            .OrderBy(m => m.SequenceNumber)
            .Select(m => m.Content)
            .ToList();

        var combinedText = string.Join("|", userMessages);
        var hash = ComputeHash(combinedText);

        return $"analysis:messages:{hash}";
    }

    private static string GenerateAdviceCacheKey(AssessmentAnalysis analysis, Guid assessmentId)
    {
        var keyData = $"{analysis.MoodScore}:{analysis.ConfidenceLevel}:{string.Join(",", analysis.ExtractedThemes)}:{string.Join(",", analysis.Challenges.Select(c => c.Description))}:{string.Join(",", analysis.Achievements)}";
        var hash = ComputeHash(keyData);

        return $"advice:analysis:{hash}";
    }

    private static string GenerateTextCacheKey(string operation, string text)
    {
        var hash = ComputeHash(text);
        return $"ai:{operation}:{hash}";
    }

    private static string ComputeHash(string input)
    {
        using var sha256 = SHA256.Create();
        var hashBytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(input));
        return Convert.ToBase64String(hashBytes)[..16]; // Take first 16 characters for shorter keys
    }

    private sealed class MoodScoreResult
    {
        public double Score { get; set; }
    }
}
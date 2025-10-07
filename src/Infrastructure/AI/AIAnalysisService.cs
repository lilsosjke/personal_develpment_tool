using Application.Abstractions.AI;
using Domain.Assessments;
using Microsoft.Extensions.Logging;
using System.Text.RegularExpressions;

namespace Infrastructure.AI;

/// <summary>
/// Basic AI analysis service using rule-based algorithms and simple NLP techniques
/// This implementation provides a foundation that can be enhanced with ML.NET or other AI libraries
/// </summary>
public class AIAnalysisService : IAIAnalysisService
{
    private readonly ILogger<AIAnalysisService> _logger;

    // Predefined word lists for sentiment and theme analysis
    private static readonly Dictionary<string, double> PositiveWords = new()
    {
        { "great", 0.8 }, { "excellent", 0.9 }, { "amazing", 0.9 }, { "wonderful", 0.8 },
        { "fantastic", 0.9 }, { "good", 0.6 }, { "happy", 0.7 }, { "excited", 0.8 },
        { "proud", 0.8 }, { "accomplished", 0.8 }, { "successful", 0.8 }, { "motivated", 0.7 },
        { "energetic", 0.7 }, { "focused", 0.7 }, { "confident", 0.8 }, { "satisfied", 0.7 },
        { "progress", 0.6 }, { "achievement", 0.8 }, { "win", 0.7 }, { "victory", 0.8 }
    };

    private static readonly Dictionary<string, double> NegativeWords = new()
    {
        { "bad", -0.6 }, { "terrible", -0.9 }, { "awful", -0.8 }, { "horrible", -0.8 },
        { "sad", -0.7 }, { "depressed", -0.8 }, { "frustrated", -0.7 }, { "angry", -0.7 },
        { "disappointed", -0.7 }, { "failed", -0.8 }, { "struggle", -0.6 }, { "difficult", -0.5 },
        { "challenging", -0.4 }, { "tired", -0.5 }, { "exhausted", -0.7 }, { "overwhelmed", -0.7 },
        { "stressed", -0.7 }, { "anxious", -0.6 }, { "worried", -0.6 }, { "problem", -0.5 }
    };

    private static readonly Dictionary<string, ChallengeCategory> ChallengeKeywords = new()
    {
        { "time", ChallengeCategory.TimeManagement }, { "busy", ChallengeCategory.TimeManagement },
        { "schedule", ChallengeCategory.TimeManagement }, { "deadline", ChallengeCategory.TimeManagement },
        { "motivation", ChallengeCategory.Motivation }, { "lazy", ChallengeCategory.Motivation },
        { "procrastination", ChallengeCategory.Motivation }, { "energy", ChallengeCategory.Motivation },
        { "money", ChallengeCategory.Resources }, { "equipment", ChallengeCategory.Resources },
        { "resources", ChallengeCategory.Resources }, { "tools", ChallengeCategory.Resources },
        { "sick", ChallengeCategory.Health }, { "tired", ChallengeCategory.Health },
        { "health", ChallengeCategory.Health }, { "pain", ChallengeCategory.Health },
        { "family", ChallengeCategory.Social }, { "friends", ChallengeCategory.Social },
        { "social", ChallengeCategory.Social }, { "relationship", ChallengeCategory.Social },
        { "weather", ChallengeCategory.Environmental }, { "noise", ChallengeCategory.Environmental },
        { "space", ChallengeCategory.Environmental }, { "location", ChallengeCategory.Environmental }
    };

    private static readonly List<string> ThemeKeywords = new()
    {
        "exercise", "fitness", "health", "diet", "nutrition", "sleep", "meditation", "mindfulness",
        "work", "career", "productivity", "learning", "education", "reading", "study",
        "family", "relationships", "social", "friends", "communication", "love",
        "creativity", "art", "music", "writing", "hobbies", "passion", "goals",
        "money", "finance", "budget", "savings", "investment", "business",
        "travel", "adventure", "exploration", "nature", "outdoors", "environment"
    };

    public AIAnalysisService(ILogger<AIAnalysisService> logger)
    {
        _logger = logger;
    }

    public async Task<AssessmentAnalysis> AnalyzeResponsesAsync(
        List<ConversationMessage> messages,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("Starting analysis of {MessageCount} conversation messages", messages.Count);

            var userResponses = messages.Where(m => m.IsUserResponse()).ToList();
            if (!userResponses.Any())
            {
                throw new InvalidOperationException("No user responses found for analysis");
            }

            var combinedText = string.Join(" ", userResponses.Select(r => r.Content));

            // Perform parallel analysis
            var analysisTask = Task.WhenAll(
                CalculateMoodScoreAsync(combinedText, cancellationToken),
                AnalyzeSentimentAsync(combinedText, cancellationToken),
                ExtractThemesAsync(combinedText, cancellationToken),
                IdentifyChallengesAsync(combinedText, cancellationToken),
                ExtractAchievementsAsync(combinedText, cancellationToken)
            );

            var results = await analysisTask;
            var moodScore = results[0];
            var sentiment = (SentimentAnalysis)results[1];
            var themes = (List<string>)results[2];
            var challenges = (List<IdentifiedChallenge>)results[3];
            var achievements = (List<string>)results[4];

            // Calculate confidence based on response length and sentiment clarity
            var confidenceLevel = CalculateConfidenceLevel(combinedText, sentiment);

            var analysis = AssessmentAnalysis.Create(
                Guid.Empty, // Will be set by the caller
                moodScore,
                confidenceLevel,
                themes,
                challenges,
                achievements,
                sentiment);

            _logger.LogInformation("Analysis completed with mood score {MoodScore} and confidence {Confidence}",
                moodScore, confidenceLevel);

            return analysis;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to analyze conversation responses");
            throw;
        }
    }

    public async Task<List<GeneratedAdvice>> GenerateAdviceAsync(
        AssessmentAnalysis analysis,
        Guid assessmentId,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("Generating advice for assessment {AssessmentId}", assessmentId);

            var advice = new List<GeneratedAdvice>();

            // Generate mood-based advice
            advice.AddRange(await GenerateMoodAdviceAsync(analysis, assessmentId));

            // Generate challenge-based advice
            advice.AddRange(await GenerateChallengeAdviceAsync(analysis, assessmentId));

            // Generate achievement-based advice
            advice.AddRange(await GenerateAchievementAdviceAsync(analysis, assessmentId));

            // Generate theme-based advice
            advice.AddRange(await GenerateThemeAdviceAsync(analysis, assessmentId));

            // Limit to top 5 most relevant advice items
            var prioritizedAdvice = advice
                .OrderByDescending(a => CalculateAdviceRelevance(a, analysis))
                .Take(5)
                .ToList();

            _logger.LogInformation("Generated {AdviceCount} pieces of advice", prioritizedAdvice.Count);

            return prioritizedAdvice;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to generate advice for assessment {AssessmentId}", assessmentId);
            throw;
        }
    }

    public async Task<double> CalculateMoodScoreAsync(string text, CancellationToken cancellationToken = default)
    {
        await Task.CompletedTask; // Simulate async operation

        if (string.IsNullOrWhiteSpace(text))
            return 5.0; // Neutral mood

        var words = TokenizeText(text);
        var sentimentScore = 0.0;
        var wordCount = 0;

        foreach (var word in words)
        {
            if (PositiveWords.TryGetValue(word, out var positiveScore))
            {
                sentimentScore += positiveScore;
                wordCount++;
            }
            else if (NegativeWords.TryGetValue(word, out var negativeScore))
            {
                sentimentScore += negativeScore;
                wordCount++;
            }
        }

        if (wordCount == 0)
            return 5.0; // Neutral if no sentiment words found

        // Convert sentiment score to 1-10 mood scale
        var averageSentiment = sentimentScore / wordCount;
        var moodScore = 5.0 + (averageSentiment * 5.0); // Scale to 1-10

        return Math.Max(1.0, Math.Min(10.0, moodScore));
    }

    public async Task<List<string>> ExtractThemesAsync(string text, CancellationToken cancellationToken = default)
    {
        await Task.CompletedTask; // Simulate async operation

        if (string.IsNullOrWhiteSpace(text))
            return new List<string>();

        var words = TokenizeText(text);
        var themes = new List<string>();

        foreach (var theme in ThemeKeywords)
        {
            if (words.Contains(theme, StringComparer.OrdinalIgnoreCase))
            {
                themes.Add(theme);
            }
        }

        // Add custom theme detection based on word frequency
        var wordFrequency = words
            .Where(w => w.Length > 4) // Only consider longer words
            .GroupBy(w => w.ToLowerInvariant())
            .Where(g => g.Count() >= 2) // Mentioned at least twice
            .OrderByDescending(g => g.Count())
            .Take(3)
            .Select(g => g.Key)
            .ToList();

        themes.AddRange(wordFrequency);

        return themes.Distinct().Take(5).ToList();
    }

    public async Task<SentimentAnalysis> AnalyzeSentimentAsync(string text, CancellationToken cancellationToken = default)
    {
        await Task.CompletedTask; // Simulate async operation

        if (string.IsNullOrWhiteSpace(text))
            return new SentimentAnalysis(0.33, 0.34, 0.33); // Neutral

        var words = TokenizeText(text);
        var positiveScore = 0.0;
        var negativeScore = 0.0;
        var totalWords = words.Count;

        foreach (var word in words)
        {
            if (PositiveWords.ContainsKey(word))
                positiveScore += 1.0;
            else if (NegativeWords.ContainsKey(word))
                negativeScore += 1.0;
        }

        if (totalWords == 0)
            return new SentimentAnalysis(0.33, 0.34, 0.33);

        var positive = positiveScore / totalWords;
        var negative = negativeScore / totalWords;
        var neutral = Math.Max(0, 1.0 - positive - negative);

        return new SentimentAnalysis(positive, neutral, negative);
    }

    public async Task<List<IdentifiedChallenge>> IdentifyChallengesAsync(string text, CancellationToken cancellationToken = default)
    {
        await Task.CompletedTask; // Simulate async operation

        if (string.IsNullOrWhiteSpace(text))
            return new List<IdentifiedChallenge>();

        var challenges = new List<IdentifiedChallenge>();
        var words = TokenizeText(text);
        var sentences = SplitIntoSentences(text);

        foreach (var sentence in sentences)
        {
            // Look for challenge indicators
            if (ContainsChallengeIndicators(sentence))
            {
                var category = DetermineChallengeCategory(sentence);
                var severity = CalculateChallengeSeverity(sentence);
                var description = ExtractChallengeDescription(sentence);

                challenges.Add(new IdentifiedChallenge(description, category, severity));
            }
        }

        return challenges.Take(3).ToList(); // Limit to top 3 challenges
    }

    private async Task<List<string>> ExtractAchievementsAsync(string text, CancellationToken cancellationToken = default)
    {
        await Task.CompletedTask; // Simulate async operation

        var achievements = new List<string>();
        var sentences = SplitIntoSentences(text);

        foreach (var sentence in sentences)
        {
            if (ContainsAchievementIndicators(sentence))
            {
                achievements.Add(sentence.Trim());
            }
        }

        return achievements.Take(3).ToList();
    }

    private async Task<List<GeneratedAdvice>> GenerateMoodAdviceAsync(AssessmentAnalysis analysis, Guid assessmentId)
    {
        var advice = new List<GeneratedAdvice>();

        if (analysis.IsPositiveMood())
        {
            advice.Add(GeneratedAdvice.Create(
                assessmentId,
                AdviceType.MotivationalTip,
                AdviceCategory.Mood,
                "Keep Up the Great Energy!",
                $"Your mood score of {analysis.MoodScore:F1}/10 shows you're in a great headspace! This positive energy is a powerful foundation for achieving your goals.",
                "Take a moment today to appreciate how good you're feeling and use this energy for something meaningful.",
                DateTime.UtcNow.AddDays(1)));
        }
        else if (analysis.IsNegativeMood())
        {
            advice.Add(GeneratedAdvice.Create(
                assessmentId,
                AdviceType.ActionableTask,
                AdviceCategory.Mood,
                "Gentle Self-Care Focus",
                "It sounds like this week has been challenging. Remember that difficult periods are temporary and part of growth.",
                "Try a 5-minute breathing exercise or take a short walk outside today.",
                DateTime.UtcNow.AddDays(1)));
        }
        else
        {
            advice.Add(GeneratedAdvice.Create(
                assessmentId,
                AdviceType.Reflection,
                AdviceCategory.Mood,
                "Balanced Perspective",
                "Your mood seems balanced this week. This is a great time to reflect on what's working well and what you'd like to adjust.",
                "Write down three things you're grateful for today.",
                DateTime.UtcNow.AddDays(2)));
        }

        return advice;
    }

    private async Task<List<GeneratedAdvice>> GenerateChallengeAdviceAsync(AssessmentAnalysis analysis, Guid assessmentId)
    {
        var advice = new List<GeneratedAdvice>();

        foreach (var challenge in analysis.Challenges.Take(2))
        {
            var adviceContent = challenge.Category switch
            {
                ChallengeCategory.TimeManagement => GenerateTimeManagementAdvice(challenge),
                ChallengeCategory.Motivation => GenerateMotivationAdvice(challenge),
                ChallengeCategory.Health => GenerateHealthAdvice(challenge),
                ChallengeCategory.Resources => GenerateResourceAdvice(challenge),
                ChallengeCategory.Social => GenerateSocialAdvice(challenge),
                ChallengeCategory.Environmental => GenerateEnvironmentalAdvice(challenge),
                _ => GenerateGeneralAdvice(challenge)
            };

            advice.Add(GeneratedAdvice.Create(
                assessmentId,
                AdviceType.ActionableTask,
                GetAdviceCategoryFromChallenge(challenge.Category),
                adviceContent.Title,
                adviceContent.Content,
                adviceContent.Task,
                DateTime.UtcNow.AddDays(3)));
        }

        return advice;
    }

    private async Task<List<GeneratedAdvice>> GenerateAchievementAdviceAsync(AssessmentAnalysis analysis, Guid assessmentId)
    {
        var advice = new List<GeneratedAdvice>();

        if (analysis.Achievements.Any())
        {
            advice.Add(GeneratedAdvice.Create(
                assessmentId,
                AdviceType.MotivationalTip,
                AdviceCategory.PersonalGrowth,
                "Celebrate Your Wins!",
                $"You've accomplished some great things this week! Recognizing achievements like '{analysis.Achievements.First()}' helps build momentum for continued success.",
                "Share one of your achievements with someone you care about today.",
                DateTime.UtcNow.AddDays(1)));
        }

        return advice;
    }

    private async Task<List<GeneratedAdvice>> GenerateThemeAdviceAsync(AssessmentAnalysis analysis, Guid assessmentId)
    {
        var advice = new List<GeneratedAdvice>();

        foreach (var theme in analysis.ExtractedThemes.Take(1))
        {
            var themeAdvice = GenerateThemeSpecificAdvice(theme, assessmentId);
            if (themeAdvice != null)
            {
                advice.Add(themeAdvice);
            }
        }

        return advice;
    }

    // Helper methods for text processing
    private static List<string> TokenizeText(string text)
    {
        return Regex.Split(text.ToLowerInvariant(), @"\W+")
            .Where(w => !string.IsNullOrWhiteSpace(w) && w.Length > 2)
            .ToList();
    }

    private static List<string> SplitIntoSentences(string text)
    {
        return Regex.Split(text, @"[.!?]+")
            .Where(s => !string.IsNullOrWhiteSpace(s))
            .Select(s => s.Trim())
            .ToList();
    }

    private static bool ContainsChallengeIndicators(string sentence)
    {
        var indicators = new[] { "struggle", "difficult", "hard", "challenge", "problem", "issue", "trouble", "failed", "couldn't", "didn't" };
        return indicators.Any(indicator => sentence.ToLowerInvariant().Contains(indicator));
    }

    private static bool ContainsAchievementIndicators(string sentence)
    {
        var indicators = new[] { "accomplished", "achieved", "succeeded", "completed", "finished", "won", "proud", "great", "excellent" };
        return indicators.Any(indicator => sentence.ToLowerInvariant().Contains(indicator));
    }

    private static ChallengeCategory DetermineChallengeCategory(string sentence)
    {
        var words = TokenizeText(sentence);

        foreach (var word in words)
        {
            if (ChallengeKeywords.TryGetValue(word, out var category))
            {
                return category;
            }
        }

        return ChallengeCategory.Other;
    }

    private static double CalculateChallengeSeverity(string sentence)
    {
        var severityWords = new Dictionary<string, double>
        {
            { "extremely", 0.9 }, { "very", 0.8 }, { "really", 0.7 }, { "quite", 0.6 },
            { "somewhat", 0.4 }, { "little", 0.3 }, { "slightly", 0.2 }
        };

        var words = TokenizeText(sentence);
        var maxSeverity = 0.5; // Default moderate severity

        foreach (var word in words)
        {
            if (severityWords.TryGetValue(word, out var severity))
            {
                maxSeverity = Math.Max(maxSeverity, severity);
            }
        }

        return maxSeverity;
    }

    private static string ExtractChallengeDescription(string sentence)
    {
        return sentence.Length > 100 ? sentence.Substring(0, 97) + "..." : sentence;
    }

    private static double CalculateConfidenceLevel(string text, SentimentAnalysis sentiment)
    {
        var textLength = text.Length;
        var lengthScore = Math.Min(1.0, textLength / 500.0); // Higher confidence with more text

        var sentimentClarity = Math.Max(sentiment.Positive, Math.Max(sentiment.Negative, sentiment.Neutral));

        return (lengthScore + sentimentClarity) / 2.0;
    }

    private static double CalculateAdviceRelevance(GeneratedAdvice advice, AssessmentAnalysis analysis)
    {
        // Simple relevance scoring based on advice type and analysis results
        var relevance = 0.5; // Base relevance

        if (advice.Type == AdviceType.ActionableTask)
            relevance += 0.2;

        if (analysis.HasMajorChallenges() && advice.Category == AdviceCategory.Mood)
            relevance += 0.3;

        if (analysis.IsPositiveMood() && advice.Type == AdviceType.MotivationalTip)
            relevance += 0.2;

        return relevance;
    }

    private static (string Title, string Content, string Task) GenerateTimeManagementAdvice(IdentifiedChallenge challenge)
    {
        return ("Time Management Strategy",
                "Time challenges are common but manageable with the right approach. Consider breaking tasks into smaller chunks and using time-blocking techniques.",
                "Try the Pomodoro Technique: work for 25 minutes, then take a 5-minute break.");
    }

    private static (string Title, string Content, string Task) GenerateMotivationAdvice(IdentifiedChallenge challenge)
    {
        return ("Motivation Boost",
                "Motivation naturally fluctuates. The key is building systems that work even when motivation is low.",
                "Set up your environment tonight to make tomorrow's first task as easy as possible.");
    }

    private static (string Title, string Content, string Task) GenerateHealthAdvice(IdentifiedChallenge challenge)
    {
        return ("Health First Approach",
                "Your health is the foundation for everything else. Small, consistent actions often have the biggest impact.",
                "Take a 10-minute walk or do 5 minutes of stretching today.");
    }

    private static (string Title, string Content, string Task) GenerateResourceAdvice(IdentifiedChallenge challenge)
    {
        return ("Resource Optimization",
                "Limited resources require creative solutions. Focus on what you can control and look for free or low-cost alternatives.",
                "Research one free resource or tool that could help with your current challenge.");
    }

    private static (string Title, string Content, string Task) GenerateSocialAdvice(IdentifiedChallenge challenge)
    {
        return ("Social Connection",
                "Social challenges can impact all areas of life. Consider reaching out for support or setting healthy boundaries.",
                "Send a message to someone you care about or schedule time for a meaningful conversation.");
    }

    private static (string Title, string Content, string Task) GenerateEnvironmentalAdvice(IdentifiedChallenge challenge)
    {
        return ("Environment Optimization",
                "Your environment significantly influences your behavior. Small changes to your space can have big impacts.",
                "Identify one small change you can make to your environment to support your goals.");
    }

    private static (string Title, string Content, string Task) GenerateGeneralAdvice(IdentifiedChallenge challenge)
    {
        return ("Challenge Navigation",
                "Every challenge is an opportunity for growth. Focus on what you can learn and how you can adapt.",
                "Write down one lesson you've learned from this challenge and how you'll apply it.");
    }

    private static AdviceCategory GetAdviceCategoryFromChallenge(ChallengeCategory challengeCategory)
    {
        return challengeCategory switch
        {
            ChallengeCategory.Health => AdviceCategory.Health,
            ChallengeCategory.Social => AdviceCategory.Relationships,
            ChallengeCategory.Motivation => AdviceCategory.Mood,
            _ => AdviceCategory.Productivity
        };
    }

    private static GeneratedAdvice? GenerateThemeSpecificAdvice(string theme, Guid assessmentId)
    {
        var themeAdvice = theme.ToLowerInvariant() switch
        {
            "exercise" or "fitness" => ("Fitness Focus", "Regular exercise is a keystone habit that positively impacts many areas of life.", "Plan your next workout session and put it in your calendar."),
            "learning" or "education" => ("Learning Journey", "Continuous learning keeps your mind sharp and opens new opportunities.", "Spend 15 minutes today learning something new in an area that interests you."),
            "work" or "career" => ("Career Development", "Investing in your professional growth pays dividends over time.", "Identify one skill you'd like to develop and take a small step toward learning it."),
            _ => null
        };

        if (themeAdvice == null)
            return null;

        return GeneratedAdvice.Create(
            assessmentId,
            AdviceType.HabitSuggestion,
            AdviceCategory.PersonalGrowth,
            themeAdvice.Value.Item1,
            themeAdvice.Value.Item2,
            themeAdvice.Value.Item3,
            DateTime.UtcNow.AddDays(2));
    }
}
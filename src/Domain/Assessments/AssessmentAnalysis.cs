using SharedKernel;

namespace Domain.Assessments;

public sealed class AssessmentAnalysis : Entity
{
    public Guid Id { get; set; }
    public Guid AssessmentId { get; set; }
    public double MoodScore { get; set; } // 1-10 scale
    public double ConfidenceLevel { get; set; } // 0-1 scale
    public List<string> ExtractedThemes { get; set; } = [];
    public List<IdentifiedChallenge> Challenges { get; set; } = [];
    public List<string> Achievements { get; set; } = [];
    public SentimentAnalysis Sentiment { get; set; } = new();
    public DateTime AnalyzedAt { get; set; }

    // Navigation property
    public WeeklyAssessment Assessment { get; set; } = null!;

    public static AssessmentAnalysis Create(
        Guid assessmentId,
        double moodScore,
        double confidenceLevel,
        List<string> themes,
        List<IdentifiedChallenge> challenges,
        List<string> achievements,
        SentimentAnalysis sentiment)
    {
        return new AssessmentAnalysis
        {
            Id = Guid.NewGuid(),
            AssessmentId = assessmentId,
            MoodScore = Math.Max(1, Math.Min(10, moodScore)), // Clamp to 1-10
            ConfidenceLevel = Math.Max(0, Math.Min(1, confidenceLevel)), // Clamp to 0-1
            ExtractedThemes = themes,
            Challenges = challenges,
            Achievements = achievements,
            Sentiment = sentiment,
            AnalyzedAt = DateTime.UtcNow
        };
    }

    public bool IsPositiveMood() => MoodScore >= 7;
    public bool IsNegativeMood() => MoodScore <= 4;
    public bool HasHighConfidence() => ConfidenceLevel >= 0.7;
    public bool HasMajorChallenges() => Challenges.Any(c => c.Severity >= 0.7);
}
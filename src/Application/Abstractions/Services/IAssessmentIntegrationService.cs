using Application.Assessments.Common;
using Domain.Assessments;

namespace Application.Abstractions.Services;

public interface IAssessmentIntegrationService
{
    /// <summary>
    /// Gets assessment data for dashboard integration
    /// </summary>
    Task<AssessmentDashboardData> GetDashboardDataAsync(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Correlates mood scores with habit completion rates
    /// </summary>
    Task<HabitMoodCorrelation> GetHabitMoodCorrelationAsync(Guid userId, int weeksBack = 12, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets assessment metrics for analytics integration
    /// </summary>
    Task<AssessmentAnalytics> GetAnalyticsDataAsync(Guid userId, DateTime? fromDate = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Creates assessment widgets for dashboard display
    /// </summary>
    Task<List<AssessmentWidget>> GetDashboardWidgetsAsync(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets insights based on assessment and habit data correlation
    /// </summary>
    Task<List<PersonalInsight>> GetPersonalInsightsAsync(Guid userId, CancellationToken cancellationToken = default);
}

public sealed class AssessmentDashboardData
{
    public ActiveAssessmentSummary? ActiveAssessment { get; set; }
    public double? CurrentMoodScore { get; set; }
    public double? MoodTrend { get; set; }
    public int CompletedAssessments { get; set; }
    public int ActiveAdviceCount { get; set; }
    public int OverdueAdviceCount { get; set; }
    public List<string> RecentThemes { get; set; } = [];
}

public sealed class HabitMoodCorrelation
{
    public double CorrelationCoefficient { get; set; }
    public List<HabitMoodDataPoint> DataPoints { get; set; } = [];
    public string Interpretation { get; set; } = string.Empty;
}

public sealed class HabitMoodDataPoint
{
    public DateTime WeekStartDate { get; set; }
    public double MoodScore { get; set; }
    public double HabitCompletionRate { get; set; }
    public int CompletedHabits { get; set; }
    public int TotalHabits { get; set; }
}

public sealed class AssessmentAnalytics
{
    public int TotalAssessments { get; set; }
    public double AverageMoodScore { get; set; }
    public double MoodImprovement { get; set; }
    public List<string> TopThemes { get; set; } = [];
    public List<ChallengeCategory> CommonChallenges { get; set; } = [];
    public int AdviceCompletionRate { get; set; }
}

public sealed class AssessmentWidget
{
    public string Type { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public object Data { get; set; } = new();
    public int Priority { get; set; }
    public bool IsActionable { get; set; }
}

public sealed class PersonalInsight
{
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public double Confidence { get; set; }
    public string? ActionSuggestion { get; set; }
    public DateTime GeneratedAt { get; set; }
}
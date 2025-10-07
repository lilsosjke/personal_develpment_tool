using Domain.Assessments;

namespace Application.Assessments.Common;

public sealed class AssessmentSummaryDto
{
    public UserAssessmentStats UserStats { get; set; } = new();
    public ActiveAssessmentSummary? ActiveAssessment { get; set; }
    public List<RecentAssessmentSummary> RecentAssessments { get; set; } = [];
    public List<ActiveAdviceSummary> ActiveAdvice { get; set; } = [];
    public MoodTrendSummary MoodTrend { get; set; } = new();
}

public sealed class UserAssessmentStats
{
    public int TotalAssessments { get; set; }
    public int CompletedAssessments { get; set; }
    public double CompletionRate { get; set; }
    public double AverageMoodScore { get; set; }
    public int CurrentStreak { get; set; }
    public int LongestStreak { get; set; }
}

public sealed class ActiveAssessmentSummary
{
    public Guid Id { get; set; }
    public DateTime WeekStartDate { get; set; }
    public int ConversationProgress { get; set; }
    public int MessageCount { get; set; }
    public string? LastBotMessage { get; set; }
}

public sealed class RecentAssessmentSummary
{
    public Guid Id { get; set; }
    public DateTime WeekStartDate { get; set; }
    public AssessmentStatus Status { get; set; }
    public double? MoodScore { get; set; }
    public DateTime? CompletedAt { get; set; }
}

public sealed class ActiveAdviceSummary
{
    public Guid Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public AdviceCategory Category { get; set; }
    public string Priority { get; set; } = string.Empty;
    public DateTime? DueDate { get; set; }
    public bool IsOverdue { get; set; }
}

public sealed class MoodTrendSummary
{
    public double CurrentMoodScore { get; set; }
    public double PreviousMoodScore { get; set; }
    public double TrendDirection { get; set; } // Positive = improving, negative = declining
    public List<WeeklyMoodPoint> WeeklyData { get; set; } = [];
}

public sealed class WeeklyMoodPoint
{
    public DateTime WeekStartDate { get; set; }
    public double MoodScore { get; set; }
    public bool HasData { get; set; }
}
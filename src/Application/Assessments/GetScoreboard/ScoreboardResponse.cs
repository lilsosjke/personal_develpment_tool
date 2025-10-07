namespace Application.Assessments.GetScoreboard;

public sealed class ScoreboardResponse
{
    public double AverageMoodScore { get; set; }
    public double MoodTrend { get; set; } // Positive = improving, negative = declining
    public int TotalAssessments { get; set; }
    public int CompletedAssessments { get; set; }
    public double CompletionRate { get; set; }
    public List<string> TopThemes { get; set; } = [];
    public List<WeeklyMoodData> WeeklyMoodData { get; set; } = [];
    public List<ThemeFrequency> ThemeFrequencies { get; set; } = [];
    public AssessmentStreak CurrentStreak { get; set; } = new();
    public AssessmentStreak LongestStreak { get; set; } = new();
}

public sealed class WeeklyMoodData
{
    public DateTime WeekStartDate { get; set; }
    public double MoodScore { get; set; }
    public bool IsCompleted { get; set; }
}

public sealed class ThemeFrequency
{
    public string Theme { get; set; } = string.Empty;
    public int Count { get; set; }
    public double Percentage { get; set; }
}

public sealed class AssessmentStreak
{
    public int WeekCount { get; set; }
    public DateTime? StartDate { get; set; }
    public DateTime? EndDate { get; set; }
}
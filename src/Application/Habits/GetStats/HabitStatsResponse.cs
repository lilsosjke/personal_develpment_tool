namespace Application.Habits.GetStats;

public sealed class HabitStatsResponse
{
    public Guid HabitId { get; set; }
    public string HabitName { get; set; } = string.Empty;
    public int CurrentStreak { get; set; }
    public int LongestStreak { get; set; }
    public double CompletionRate { get; set; }
    public int TotalCompletions { get; set; }
    public DateTime? LastCompletedAt { get; set; }
    public List<WeeklyStats> WeeklyStats { get; set; } = [];
    public List<MonthlyStats> MonthlyStats { get; set; } = [];
}

public sealed class WeeklyStats
{
    public DateTime WeekStartDate { get; set; }
    public int CompletionsThisWeek { get; set; }
    public double WeeklyCompletionRate { get; set; }
}

public sealed class MonthlyStats
{
    public int Year { get; set; }
    public int Month { get; set; }
    public int CompletionsThisMonth { get; set; }
    public double MonthlyCompletionRate { get; set; }
}
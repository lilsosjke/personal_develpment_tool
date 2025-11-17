namespace Application.Goals.GetGoalStatistics;

public sealed class GoalStatisticsResponse
{
    public Guid GoalId { get; set; }
    public int TotalLogs { get; set; }
    public int CompletedLogs { get; set; }
    public double CompletionRate { get; set; }
    public int CurrentStreak { get; set; }
    public int LongestStreak { get; set; }
    public DateTime? LastLogDate { get; set; }
}

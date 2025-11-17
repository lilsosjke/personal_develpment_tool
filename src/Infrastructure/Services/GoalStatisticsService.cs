using Application.Abstractions.Data;
using Application.Abstractions.Services;
using Application.Goals.GetGoalStatistics;
using Domain.Goals;

namespace Infrastructure.Services;

public sealed class GoalStatisticsService : IGoalStatisticsService
{
    private readonly IProgressLogRepository _progressLogRepository;

    public GoalStatisticsService(IProgressLogRepository progressLogRepository)
    {
        _progressLogRepository = progressLogRepository;
    }

    public async Task<GoalStatisticsResponse> CalculateStatisticsAsync(
        Guid goalId,
        DateTime? startDate,
        DateTime? endDate,
        CancellationToken cancellationToken = default)
    {
        List<ProgressLog> logs = await _progressLogRepository.GetByGoalIdAsync(
            goalId,
            startDate,
            endDate,
            cancellationToken);

        int totalLogs = logs.Count;
        int completedLogs = CountCompletedLogs(logs);
        double completionRate = totalLogs > 0 ? (double)completedLogs / totalLogs : 0.0;
        (int currentStreak, int longestStreak) = CalculateStreaks(logs);
        DateTime? lastLogDate = logs.Count > 0 ? logs.Max(static l => l.LogDate) : null;

        return new GoalStatisticsResponse
        {
            GoalId = goalId,
            TotalLogs = totalLogs,
            CompletedLogs = completedLogs,
            CompletionRate = completionRate,
            CurrentStreak = currentStreak,
            LongestStreak = longestStreak,
            LastLogDate = lastLogDate
        };
    }

    private int CountCompletedLogs(List<ProgressLog> logs)
    {
        int completedCount = 0;

        foreach (ProgressLog log in logs)
        {
            bool isCompleted = log.Value.Type == ProgressType.Boolean && log.Value.IsCompleted == true ||
                               log.Value.Type == ProgressType.Percentage && log.Value.PercentageCompleted >= 100;

            if (isCompleted)
            {
                completedCount++;
            }
        }

        return completedCount;
    }

    private (int CurrentStreak, int LongestStreak) CalculateStreaks(List<ProgressLog> logs)
    {
        if (logs.Count == 0)
        {
            return (0, 0);
        }

        // Sort logs by date descending
        var sortedLogs = logs.OrderByDescending(static l => l.LogDate).ToList();

        int currentStreak = 0;
        int longestStreak = 0;
        int tempStreak = 0;
        DateTime? previousDate = null;

        foreach (ProgressLog log in sortedLogs)
        {
            // Only count completed logs for streaks
            bool isCompleted = log.Value.Type == ProgressType.Boolean && log.Value.IsCompleted == true ||
                               log.Value.Type == ProgressType.Percentage && log.Value.PercentageCompleted >= 100;

            if (!isCompleted)
            {
                continue;
            }

            if (previousDate == null)
            {
                // First completed log
                tempStreak = 1;
                currentStreak = 1;
            }
            else
            {
                int daysDifference = (previousDate.Value - log.LogDate).Days;

                if (daysDifference == 1)
                {
                    // Consecutive day
                    tempStreak++;
                    if (previousDate.Value.Date >= DateTime.Today.AddDays(-1))
                    {
                        currentStreak = tempStreak;
                    }
                }
                else
                {
                    // Streak broken
                    tempStreak = 1;
                    if (previousDate.Value.Date < DateTime.Today.AddDays(-1))
                    {
                        currentStreak = 0;
                    }
                }
            }

            longestStreak = Math.Max(longestStreak, tempStreak);
            previousDate = log.LogDate;
        }

        // Check if current streak is still active (last log should be today or yesterday)
        if (sortedLogs.Count > 0)
        {
            ProgressLog? mostRecentCompletedLog = sortedLogs.FirstOrDefault(static l =>
                l.Value.Type == ProgressType.Boolean && l.Value.IsCompleted == true ||
                l.Value.Type == ProgressType.Percentage && l.Value.PercentageCompleted >= 100);

            if (mostRecentCompletedLog != null && mostRecentCompletedLog.LogDate.Date < DateTime.Today.AddDays(-1))
            {
                currentStreak = 0;
            }
        }

        return (currentStreak, longestStreak);
    }
}

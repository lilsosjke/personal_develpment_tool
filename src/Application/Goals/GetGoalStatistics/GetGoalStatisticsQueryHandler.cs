using Application.Abstractions.Authentication;
using Application.Abstractions.Data;
using Application.Abstractions.Messaging;
using Domain.Goals;
using Microsoft.EntityFrameworkCore;
using SharedKernel;

namespace Application.Goals.GetGoalStatistics;

internal sealed class GetGoalStatisticsQueryHandler(IApplicationDbContext context, IUserContext userContext)
    : IQueryHandler<GetGoalStatisticsQuery, GoalStatisticsResponse>
{
    public async Task<Result<GoalStatisticsResponse>> Handle(
        GetGoalStatisticsQuery query,
        CancellationToken cancellationToken)
    {
        Goal? goal = await context.Goals
            .AsNoTracking()
            .SingleOrDefaultAsync(g => g.Id == query.GoalId, cancellationToken);

        if (goal is null)
        {
            return Result.Failure<GoalStatisticsResponse>(GoalErrors.NotFound(query.GoalId));
        }

        if (goal.UserId != userContext.UserId)
        {
            return Result.Failure<GoalStatisticsResponse>(GoalErrors.Unauthorized);
        }

        IQueryable<ProgressLog> logsQuery = context.ProgressLogs
            .Where(pl => pl.GoalId == query.GoalId);

        if (query.StartDate.HasValue)
        {
            logsQuery = logsQuery.Where(pl => pl.LogDate >= query.StartDate.Value);
        }

        if (query.EndDate.HasValue)
        {
            logsQuery = logsQuery.Where(pl => pl.LogDate <= query.EndDate.Value);
        }

        List<ProgressLog> logs = await logsQuery
            .OrderBy(pl => pl.LogDate)
            .ToListAsync(cancellationToken);

        int totalLogs = logs.Count;
        int completedLogs = logs.Count(pl =>
            pl.Value.Type == ProgressType.Boolean && pl.Value.IsCompleted == true ||
            pl.Value.Type == ProgressType.Percentage && pl.Value.PercentageCompleted == 100);

        double completionRate = totalLogs > 0 ? (double)completedLogs / totalLogs : 0;

        DateTime? lastLogDate = logs.Any() ? logs.Max(pl => pl.LogDate) : null;

        // Calculate streaks
        (int currentStreak, int longestStreak) = CalculateStreaks(logs);

        var response = new GoalStatisticsResponse
        {
            GoalId = query.GoalId,
            TotalLogs = totalLogs,
            CompletedLogs = completedLogs,
            CompletionRate = completionRate,
            CurrentStreak = currentStreak,
            LongestStreak = longestStreak,
            LastLogDate = lastLogDate
        };

        return response;
    }

    private static (int CurrentStreak, int LongestStreak) CalculateStreaks(List<ProgressLog> logs)
    {
        if (logs.Count == 0)
        {
            return (0, 0);
        }

        // Get completed logs only
        var completedLogs = logs
            .Where(static pl =>
                pl.Value.Type == ProgressType.Boolean && pl.Value.IsCompleted == true ||
                pl.Value.Type == ProgressType.Percentage && pl.Value.PercentageCompleted == 100)
            .OrderByDescending(static pl => pl.LogDate)
            .ToList();

        if (completedLogs.Count == 0)
        {
            return (0, 0);
        }

        int currentStreak = 0;
        int longestStreak = 0;
        int tempStreak = 1;

        // Calculate current streak (from most recent date backwards)
        DateTime? previousDate = completedLogs[0].LogDate;
        currentStreak = 1;

        for (int i = 1; i < completedLogs.Count; i++)
        {
            DateTime currentDate = completedLogs[i].LogDate;

            if (previousDate.HasValue && (previousDate.Value - currentDate).Days == 1)
            {
                currentStreak++;
                previousDate = currentDate;
            }
            else
            {
                break;
            }
        }

        // Calculate longest streak
        for (int i = 0; i < completedLogs.Count; i++)
        {
            if (i == 0)
            {
                tempStreak = 1;
                longestStreak = 1;
                continue;
            }

            DateTime currentDate = completedLogs[i].LogDate;
            DateTime prevDate = completedLogs[i - 1].LogDate;

            if ((prevDate - currentDate).Days == 1)
            {
                tempStreak++;
                longestStreak = Math.Max(longestStreak, tempStreak);
            }
            else
            {
                tempStreak = 1;
            }
        }

        return (currentStreak, longestStreak);
    }
}

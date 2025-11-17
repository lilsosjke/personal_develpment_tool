using Application.Abstractions.Authentication;
using Application.Abstractions.Data;
using Application.Abstractions.Messaging;
using Domain.Goals;
using Microsoft.EntityFrameworkCore;
using SharedKernel;

namespace Application.Progress.GetProgressHistory;

internal sealed class GetProgressHistoryQueryHandler(IApplicationDbContext context, IUserContext userContext)
    : IQueryHandler<GetProgressHistoryQuery, List<ProgressLogResponse>>
{
    public async Task<Result<List<ProgressLogResponse>>> Handle(
        GetProgressHistoryQuery query,
        CancellationToken cancellationToken)
    {
        Goal? goal = await context.Goals
            .AsNoTracking()
            .SingleOrDefaultAsync(g => g.Id == query.GoalId, cancellationToken);

        if (goal is null)
        {
            return Result.Failure<List<ProgressLogResponse>>(GoalErrors.NotFound(query.GoalId));
        }

        if (goal.UserId != userContext.UserId)
        {
            return Result.Failure<List<ProgressLogResponse>>(GoalErrors.Unauthorized);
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

        List<ProgressLogResponse> logs = await logsQuery
            .AsNoTracking()
            .OrderByDescending(pl => pl.LogDate)
            .Select(pl => new ProgressLogResponse
            {
                Id = pl.Id,
                GoalId = pl.GoalId,
                LogDate = pl.LogDate,
                ProgressValue = FormatProgressValue(pl.Value),
                Notes = pl.Notes
            })
            .ToListAsync(cancellationToken);

        return logs;
    }

    private static string FormatProgressValue(ProgressValue value)
    {
        return value.Type switch
        {
            ProgressType.Boolean => value.IsCompleted == true ? "Completed" : "Not Completed",
            ProgressType.Percentage => $"{value.PercentageCompleted}%",
            _ => "Unknown"
        };
    }
}

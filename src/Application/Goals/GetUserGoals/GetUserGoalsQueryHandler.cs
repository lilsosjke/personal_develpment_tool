using Application.Abstractions.Authentication;
using Application.Abstractions.Data;
using Application.Abstractions.Messaging;
using Domain.Goals;
using Domain.Users;
using Microsoft.EntityFrameworkCore;
using SharedKernel;

namespace Application.Goals.GetUserGoals;

internal sealed class GetUserGoalsQueryHandler(IApplicationDbContext context, IUserContext userContext)
    : IQueryHandler<GetUserGoalsQuery, List<GoalResponse>>
{
    public async Task<Result<List<GoalResponse>>> Handle(GetUserGoalsQuery query, CancellationToken cancellationToken)
    {
        if (query.UserId != userContext.UserId)
        {
            return Result.Failure<List<GoalResponse>>(UserErrors.Unauthorized());
        }

        IQueryable<Goal> goalsQuery = context.Goals
            .Include(g => g.ProgressLogs)
            .Where(g => g.UserId == query.UserId);

        if (query.IsActive.HasValue)
        {
            goalsQuery = goalsQuery.Where(g => g.IsActive == query.IsActive.Value);
        }

        List<GoalResponse> goals = await goalsQuery
            .Select(g => new GoalResponse
            {
                Id = g.Id,
                Title = g.Title,
                Description = g.Description,
                Category = g.Category,
                Frequency = g.Frequency,
                StartDate = g.StartDate,
                EndDate = g.EndDate,
                IsActive = g.IsActive,
                TotalLogs = g.ProgressLogs.Count,
                CompletedLogs = g.ProgressLogs.Count(pl =>
                    pl.Value.Type == ProgressType.Boolean && pl.Value.IsCompleted == true ||
                    pl.Value.Type == ProgressType.Percentage && pl.Value.PercentageCompleted == 100)
            })
            .ToListAsync(cancellationToken);

        return goals;
    }
}

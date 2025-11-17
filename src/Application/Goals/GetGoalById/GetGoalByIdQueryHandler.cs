using Application.Abstractions.Authentication;
using Application.Abstractions.Data;
using Application.Abstractions.Messaging;
using Domain.Goals;
using Microsoft.EntityFrameworkCore;
using SharedKernel;

namespace Application.Goals.GetGoalById;

internal sealed class GetGoalByIdQueryHandler(IApplicationDbContext context, IUserContext userContext)
    : IQueryHandler<GetGoalByIdQuery, GoalResponse>
{
    public async Task<Result<GoalResponse>> Handle(GetGoalByIdQuery query, CancellationToken cancellationToken)
    {
        Goal? goal = await context.Goals
            .Include(g => g.ProgressLogs)
            .SingleOrDefaultAsync(g => g.Id == query.GoalId, cancellationToken);

        if (goal is null)
        {
            return Result.Failure<GoalResponse>(GoalErrors.NotFound(query.GoalId));
        }

        if (goal.UserId != userContext.UserId)
        {
            return Result.Failure<GoalResponse>(GoalErrors.Unauthorized);
        }

        var response = new GoalResponse
        {
            Id = goal.Id,
            UserId = goal.UserId,
            Title = goal.Title,
            Description = goal.Description,
            Category = goal.Category,
            Frequency = goal.Frequency,
            StartDate = goal.StartDate,
            EndDate = goal.EndDate,
            IsActive = goal.IsActive,
            TotalLogs = goal.ProgressLogs.Count,
            CompletedLogs = goal.ProgressLogs.Count(pl => 
                pl.Value.Type == ProgressType.Boolean && pl.Value.IsCompleted == true ||
                pl.Value.Type == ProgressType.Percentage && pl.Value.PercentageCompleted == 100)
        };

        return response;
    }
}

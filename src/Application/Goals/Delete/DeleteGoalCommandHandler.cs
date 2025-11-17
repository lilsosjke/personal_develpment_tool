using Application.Abstractions.Authentication;
using Application.Abstractions.Data;
using Application.Abstractions.Messaging;
using Domain.Goals;
using Domain.Users;
using Microsoft.EntityFrameworkCore;
using SharedKernel;

namespace Application.Goals.Delete;

internal sealed class DeleteGoalCommandHandler(
    IApplicationDbContext context,
    IUserContext userContext)
    : ICommandHandler<DeleteGoalCommand>
{
    public async Task<Result> Handle(DeleteGoalCommand command, CancellationToken cancellationToken)
    {
        if (userContext.UserId != command.UserId)
        {
            return Result.Failure(UserErrors.Unauthorized());
        }

        Goal? goal = await context.Goals
            .Include(g => g.ProgressLogs)
            .SingleOrDefaultAsync(g => g.Id == command.GoalId, cancellationToken);

        if (goal is null)
        {
            return Result.Failure(GoalErrors.NotFound(command.GoalId));
        }

        if (goal.UserId != command.UserId)
        {
            return Result.Failure(GoalErrors.Unauthorized);
        }

        context.Goals.Remove(goal);

        await context.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}

using Application.Abstractions.Authentication;
using Application.Abstractions.Data;
using Application.Abstractions.Messaging;
using Domain.Goals;
using Domain.Users;
using Microsoft.EntityFrameworkCore;
using SharedKernel;

namespace Application.Goals.Update;

internal sealed class UpdateGoalCommandHandler(
    IApplicationDbContext context,
    IDateTimeProvider dateTimeProvider,
    IUserContext userContext)
    : ICommandHandler<UpdateGoalCommand>
{
    public async Task<Result> Handle(UpdateGoalCommand command, CancellationToken cancellationToken)
    {
        if (userContext.UserId != command.UserId)
        {
            return Result.Failure(UserErrors.Unauthorized());
        }

        Goal? goal = await context.Goals
            .SingleOrDefaultAsync(g => g.Id == command.GoalId, cancellationToken);

        if (goal is null)
        {
            return Result.Failure(GoalErrors.NotFound(command.GoalId));
        }

        if (goal.UserId != command.UserId)
        {
            return Result.Failure(GoalErrors.Unauthorized);
        }

        Result updateResult = goal.Update(
            command.Title,
            command.Description,
            command.Category,
            command.Frequency,
            dateTimeProvider.UtcNow);

        if (updateResult.IsFailure)
        {
            return updateResult;
        }

        await context.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}

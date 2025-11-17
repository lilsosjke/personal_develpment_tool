using Application.Abstractions.Authentication;
using Application.Abstractions.Data;
using Application.Abstractions.Messaging;
using Domain.Goals;
using Domain.Users;
using Microsoft.EntityFrameworkCore;
using SharedKernel;

namespace Application.Goals.Create;

internal sealed class CreateGoalCommandHandler(
    IApplicationDbContext context,
    IDateTimeProvider dateTimeProvider,
    IUserContext userContext)
    : ICommandHandler<CreateGoalCommand, Guid>
{
    public async Task<Result<Guid>> Handle(CreateGoalCommand command, CancellationToken cancellationToken)
    {
        if (userContext.UserId != command.UserId)
        {
            return Result.Failure<Guid>(UserErrors.Unauthorized());
        }

        User? user = await context.Users.AsNoTracking()
            .SingleOrDefaultAsync(u => u.Id == command.UserId, cancellationToken);

        if (user is null)
        {
            return Result.Failure<Guid>(UserErrors.NotFound(command.UserId));
        }

        Result<Goal> goalResult = Goal.Create(
            command.UserId,
            command.Title,
            command.Description,
            command.Category,
            command.Frequency,
            command.StartDate,
            dateTimeProvider.UtcNow);

        if (goalResult.IsFailure)
        {
            return Result.Failure<Guid>(goalResult.Error);
        }

        context.Goals.Add(goalResult.Value);

        await context.SaveChangesAsync(cancellationToken);

        return goalResult.Value.Id;
    }
}

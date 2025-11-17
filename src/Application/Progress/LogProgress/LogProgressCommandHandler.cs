using Application.Abstractions.Authentication;
using Application.Abstractions.Data;
using Application.Abstractions.Messaging;
using Domain.Goals;
using Domain.Users;
using Microsoft.EntityFrameworkCore;
using SharedKernel;

namespace Application.Progress.LogProgress;

internal sealed class LogProgressCommandHandler(
    IApplicationDbContext context,
    IDateTimeProvider dateTimeProvider,
    IUserContext userContext)
    : ICommandHandler<LogProgressCommand, Guid>
{
    public async Task<Result<Guid>> Handle(LogProgressCommand command, CancellationToken cancellationToken)
    {
        if (userContext.UserId != command.UserId)
        {
            return Result.Failure<Guid>(UserErrors.Unauthorized());
        }

        Goal? goal = await context.Goals.AsNoTracking()
            .SingleOrDefaultAsync(g => g.Id == command.GoalId, cancellationToken);

        if (goal is null)
        {
            return Result.Failure<Guid>(GoalErrors.NotFound(command.GoalId));
        }

        if (goal.UserId != command.UserId)
        {
            return Result.Failure<Guid>(GoalErrors.Unauthorized);
        }

        // Create ProgressValue based on provided input
        Result<ProgressValue> progressValueResult;
        if (command.IsCompleted.HasValue)
        {
            progressValueResult = ProgressValue.CreateBoolean(command.IsCompleted.Value);
        }
        else if (command.PercentageCompleted.HasValue)
        {
            progressValueResult = ProgressValue.CreatePercentage(command.PercentageCompleted.Value);
        }
        else
        {
            return Result.Failure<Guid>(
                Error.Failure("ProgressLog.MissingValue", "Either IsCompleted or PercentageCompleted must be provided"));
        }

        if (progressValueResult.IsFailure)
        {
            return Result.Failure<Guid>(progressValueResult.Error);
        }

        Result<ProgressLog> progressLogResult = ProgressLog.Create(
            command.GoalId,
            command.UserId,
            command.LogDate,
            progressValueResult.Value,
            command.Notes,
            dateTimeProvider.UtcNow);

        if (progressLogResult.IsFailure)
        {
            return Result.Failure<Guid>(progressLogResult.Error);
        }

        context.ProgressLogs.Add(progressLogResult.Value);

        await context.SaveChangesAsync(cancellationToken);

        return progressLogResult.Value.Id;
    }
}

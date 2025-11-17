using Application.Abstractions.Authentication;
using Application.Abstractions.Data;
using Application.Abstractions.Messaging;
using Domain.SelfChecks;
using Domain.Users;
using Microsoft.EntityFrameworkCore;
using SharedKernel;

namespace Application.SelfChecks.Create;

internal sealed class CreateSelfCheckCommandHandler(
    IApplicationDbContext context,
    IDateTimeProvider dateTimeProvider,
    IUserContext userContext)
    : ICommandHandler<CreateSelfCheckCommand, Guid>
{
    public async Task<Result<Guid>> Handle(CreateSelfCheckCommand command, CancellationToken cancellationToken)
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

        // Check for existing self-check on the same date
        DateTime normalizedDate = command.CheckDate.Date;
        bool existingSelfCheck = await context.SelfChecks
            .AnyAsync(sc => sc.UserId == command.UserId && sc.CheckDate == normalizedDate, cancellationToken);

        if (existingSelfCheck)
        {
            return Result.Failure<Guid>(SelfCheckErrors.DuplicateEntry);
        }

        Result<SelfCheck> selfCheckResult = SelfCheck.Create(
            command.UserId,
            command.CheckDate,
            command.Mood,
            command.Motivation,
            command.Energy,
            command.Notes,
            dateTimeProvider.UtcNow);

        if (selfCheckResult.IsFailure)
        {
            return Result.Failure<Guid>(selfCheckResult.Error);
        }

        context.SelfChecks.Add(selfCheckResult.Value);

        await context.SaveChangesAsync(cancellationToken);

        return selfCheckResult.Value.Id;
    }
}

using Application.Abstractions.Authentication;
using Application.Abstractions.Data;
using Application.Abstractions.Messaging;
using Domain.Habits;
using Domain.Users;
using Microsoft.EntityFrameworkCore;
using SharedKernel;

namespace Application.Habits.Complete;

internal sealed class CompleteHabitCommandHandler(
    IApplicationDbContext context,
    IUserContext userContext)
    : ICommandHandler<CompleteHabitCommand, Guid>
{
    public async Task<Result<Guid>> Handle(CompleteHabitCommand command, CancellationToken cancellationToken)
    {
        if (userContext.UserId != command.UserId)
        {
            return Result.Failure<Guid>(UserErrors.Unauthorized());
        }

        Habit? habit = await context.Habits
            .SingleOrDefaultAsync(h => h.Id == command.HabitId && h.UserId == command.UserId && h.IsActive, cancellationToken);

        if (habit is null)
        {
            return Result.Failure<Guid>(HabitErrors.NotFound(command.HabitId));
        }

        // Check if habit is already completed today
        DateTime today = DateTime.UtcNow.Date;
        bool alreadyCompletedToday = await context.HabitEntries
            .AnyAsync(he => he.HabitId == command.HabitId &&
                           he.UserId == command.UserId &&
                           he.CompletedAt.Date == today, cancellationToken);

        if (alreadyCompletedToday)
        {
            return Result.Failure<Guid>(HabitErrors.AlreadyCompletedToday(command.HabitId));
        }

        var habitEntry = HabitEntry.Create(
            command.HabitId,
            command.UserId,
            command.Notes);

        context.HabitEntries.Add(habitEntry);

        await context.SaveChangesAsync(cancellationToken);

        return habitEntry.Id;
    }
}
using Application.Abstractions.Authentication;
using Application.Abstractions.Data;
using Application.Abstractions.Messaging;
using Domain.Habits;
using Domain.Users;
using Microsoft.EntityFrameworkCore;
using SharedKernel;

namespace Application.Habits.Delete;

internal sealed class DeleteHabitCommandHandler(
    IApplicationDbContext context,
    IUserContext userContext)
    : ICommandHandler<DeleteHabitCommand>
{
    public async Task<Result> Handle(DeleteHabitCommand command, CancellationToken cancellationToken)
    {
        if (userContext.UserId != command.UserId)
        {
            return Result.Failure(UserErrors.Unauthorized());
        }

        Habit? habit = await context.Habits
            .SingleOrDefaultAsync(h => h.Id == command.HabitId && h.UserId == command.UserId, cancellationToken);

        if (habit is null)
        {
            return Result.Failure(HabitErrors.NotFound(command.HabitId));
        }

        // Instead of hard delete, deactivate the habit to preserve tracking history
        habit.Deactivate();

        // Also remove all associated habit entries if we want to completely delete
        var habitEntries = await context.HabitEntries
            .Where(he => he.HabitId == command.HabitId)
            .ToListAsync(cancellationToken);

        context.HabitEntries.RemoveRange(habitEntries);
        context.Habits.Remove(habit);

        await context.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
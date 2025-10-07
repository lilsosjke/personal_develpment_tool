using Application.Abstractions.Authentication;
using Application.Abstractions.Data;
using Application.Abstractions.Messaging;
using Domain.Habits;
using Domain.Users;
using Microsoft.EntityFrameworkCore;
using SharedKernel;

namespace Application.Habits.Update;

internal sealed class UpdateHabitCommandHandler(
    IApplicationDbContext context,
    IUserContext userContext)
    : ICommandHandler<UpdateHabitCommand>
{
    public async Task<Result> Handle(UpdateHabitCommand command, CancellationToken cancellationToken)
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

        habit.Update(
            command.Name,
            command.Description,
            command.Frequency);

        await context.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
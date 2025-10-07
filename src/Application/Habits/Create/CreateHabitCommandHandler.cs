using Application.Abstractions.Authentication;
using Application.Abstractions.Data;
using Application.Abstractions.Messaging;
using Domain.Habits;
using Domain.Users;
using Microsoft.EntityFrameworkCore;
using SharedKernel;

namespace Application.Habits.Create;

internal sealed class CreateHabitCommandHandler(
    IApplicationDbContext context,
    IUserContext userContext)
    : ICommandHandler<CreateHabitCommand, Guid>
{
    public async Task<Result<Guid>> Handle(CreateHabitCommand command, CancellationToken cancellationToken)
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

        var habit = Habit.Create(
            command.UserId,
            command.Name,
            command.Description,
            command.Frequency,
            command.StartDate);

        context.Habits.Add(habit);

        await context.SaveChangesAsync(cancellationToken);

        return habit.Id;
    }
}
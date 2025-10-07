using Application.Abstractions.Messaging;

namespace Application.Habits.Delete;

public sealed class DeleteHabitCommand : ICommand
{
    public Guid HabitId { get; set; }
    public Guid UserId { get; set; }
}
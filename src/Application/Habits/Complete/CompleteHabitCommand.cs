using Application.Abstractions.Messaging;

namespace Application.Habits.Complete;

public sealed class CompleteHabitCommand : ICommand<Guid>
{
    public Guid HabitId { get; set; }
    public Guid UserId { get; set; }
    public string? Notes { get; set; }
}
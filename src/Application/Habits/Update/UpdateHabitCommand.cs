using Application.Abstractions.Messaging;
using Domain.Habits;

namespace Application.Habits.Update;

public sealed class UpdateHabitCommand : ICommand
{
    public Guid HabitId { get; set; }
    public Guid UserId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public HabitFrequency Frequency { get; set; }
}
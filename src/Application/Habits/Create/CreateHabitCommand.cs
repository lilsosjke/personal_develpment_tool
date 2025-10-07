using Application.Abstractions.Messaging;
using Domain.Habits;

namespace Application.Habits.Create;

public sealed class CreateHabitCommand : ICommand<Guid>
{
    public Guid UserId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public HabitFrequency Frequency { get; set; }
    public DateTime? StartDate { get; set; }
}
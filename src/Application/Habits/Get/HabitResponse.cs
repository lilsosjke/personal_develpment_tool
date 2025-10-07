using Domain.Habits;

namespace Application.Habits.Get;

public sealed class HabitResponse
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public HabitFrequency Frequency { get; set; }
    public DateTime StartDate { get; set; }
    public bool IsActive { get; set; }
    public int CurrentStreak { get; set; }
    public double CompletionRate { get; set; }
    public bool CompletedToday { get; set; }
}
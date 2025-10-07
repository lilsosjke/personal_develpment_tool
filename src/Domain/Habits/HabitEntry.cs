using SharedKernel;

namespace Domain.Habits;

public sealed class HabitEntry : Entity
{
    public Guid Id { get; set; }
    public Guid HabitId { get; set; }
    public Guid UserId { get; set; }
    public DateTime CompletedAt { get; set; }
    public string? Notes { get; set; }

    public static HabitEntry Create(Guid habitId, Guid userId, string? notes = null)
    {
        var entry = new HabitEntry
        {
            Id = Guid.NewGuid(),
            HabitId = habitId,
            UserId = userId,
            CompletedAt = DateTime.UtcNow,
            Notes = notes
        };

        entry.Raise(new HabitCompletedDomainEvent(habitId, userId, entry.CompletedAt));
        return entry;
    }
}
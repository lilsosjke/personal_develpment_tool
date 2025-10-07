using SharedKernel;

namespace Domain.Habits;

public sealed class Habit : Entity
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public HabitFrequency Frequency { get; set; }
    public DateTime StartDate { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; }

    public static Habit Create(Guid userId, string name, string description, HabitFrequency frequency, DateTime? startDate = null)
    {
        var habit = new Habit
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            Name = name,
            Description = description,
            Frequency = frequency,
            StartDate = startDate ?? DateTime.UtcNow.Date,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        habit.Raise(new HabitCreatedDomainEvent(habit.Id, userId));
        return habit;
    }

    public void Update(string name, string description, HabitFrequency frequency)
    {
        Name = name;
        Description = description;
        Frequency = frequency;

        Raise(new HabitUpdatedDomainEvent(Id, UserId));
    }

    public void Deactivate()
    {
        IsActive = false;
        Raise(new HabitDeactivatedDomainEvent(Id, UserId));
    }
}
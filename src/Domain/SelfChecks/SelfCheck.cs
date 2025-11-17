using SharedKernel;

namespace Domain.SelfChecks;

public sealed class SelfCheck : Entity
{
    public Guid Id { get; private set; }
    public Guid UserId { get; private set; }
    public DateTime CheckDate { get; private set; }
    public MoodLevel Mood { get; private set; }
    public MotivationLevel Motivation { get; private set; }
    public EnergyLevel Energy { get; private set; }
    public string? Notes { get; private set; }
    public DateTime CreatedAt { get; private set; }

    private SelfCheck()
    {
        // Required for EF Core
    }

    private SelfCheck(
        Guid id,
        Guid userId,
        DateTime checkDate,
        MoodLevel mood,
        MotivationLevel motivation,
        EnergyLevel energy,
        string? notes,
        DateTime createdAt)
    {
        Id = id;
        UserId = userId;
        CheckDate = checkDate;
        Mood = mood;
        Motivation = motivation;
        Energy = energy;
        Notes = notes;
        CreatedAt = createdAt;
    }

    public static Result<SelfCheck> Create(
        Guid userId,
        DateTime checkDate,
        MoodLevel mood,
        MotivationLevel motivation,
        EnergyLevel energy,
        string? notes,
        DateTime createdAt)
    {
        if (notes?.Length > 500)
        {
            return Result.Failure<SelfCheck>(SelfCheckErrors.InvalidNotes);
        }

        var selfCheck = new SelfCheck(
            Guid.NewGuid(),
            userId,
            checkDate.Date, // Normalize to date only
            mood,
            motivation,
            energy,
            notes,
            createdAt);

        selfCheck.Raise(new SelfCheckCompletedDomainEvent(selfCheck.UserId, selfCheck.CheckDate));

        return Result.Success(selfCheck);
    }
}

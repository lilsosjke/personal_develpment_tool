using SharedKernel;

namespace Domain.Goals;

public sealed class Goal : Entity
{
    public Guid Id { get; private set; }
    public Guid UserId { get; private set; }
    public string Title { get; private set; }
    public string Description { get; private set; }
    public GoalCategory Category { get; private set; }
    public GoalFrequency Frequency { get; private set; }
    public DateTime StartDate { get; private set; }
    public DateTime? EndDate { get; private set; }
    public bool IsActive { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime? UpdatedAt { get; private set; }

    // Navigation properties
    public ICollection<ProgressLog> ProgressLogs { get; private set; } = new List<ProgressLog>();

    private Goal()
    {
        // Required for EF Core
    }

    private Goal(
        Guid id,
        Guid userId,
        string title,
        string description,
        GoalCategory category,
        GoalFrequency frequency,
        DateTime startDate,
        DateTime createdAt)
    {
        Id = id;
        UserId = userId;
        Title = title;
        Description = description;
        Category = category;
        Frequency = frequency;
        StartDate = startDate;
        IsActive = true;
        CreatedAt = createdAt;
    }

    public static Result<Goal> Create(
        Guid userId,
        string title,
        string description,
        GoalCategory category,
        GoalFrequency frequency,
        DateTime startDate,
        DateTime createdAt)
    {
        if (string.IsNullOrWhiteSpace(title) || title.Length > 200)
        {
            return Result.Failure<Goal>(GoalErrors.InvalidTitle);
        }

        if (description?.Length > 1000)
        {
            return Result.Failure<Goal>(GoalErrors.InvalidDescription);
        }

        var goal = new Goal(
            Guid.NewGuid(),
            userId,
            title,
            description ?? string.Empty,
            category,
            frequency,
            startDate,
            createdAt);

        goal.Raise(new GoalCreatedDomainEvent(goal.Id, goal.UserId));

        return Result.Success(goal);
    }

    public Result Update(
        string title,
        string description,
        GoalCategory category,
        GoalFrequency frequency,
        DateTime updatedAt)
    {
        if (string.IsNullOrWhiteSpace(title) || title.Length > 200)
        {
            return Result.Failure(GoalErrors.InvalidTitle);
        }

        if (description?.Length > 1000)
        {
            return Result.Failure(GoalErrors.InvalidDescription);
        }

        Title = title;
        Description = description ?? string.Empty;
        Category = category;
        Frequency = frequency;
        UpdatedAt = updatedAt;

        return Result.Success();
    }

    public Result Deactivate(DateTime updatedAt)
    {
        IsActive = false;
        EndDate = updatedAt;
        UpdatedAt = updatedAt;

        return Result.Success();
    }
}

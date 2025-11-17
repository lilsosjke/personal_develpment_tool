using SharedKernel;

namespace Domain.Goals;

public sealed class ProgressLog : Entity
{
    public Guid Id { get; private set; }
    public Guid GoalId { get; private set; }
    public Guid UserId { get; private set; }
    public DateTime LogDate { get; private set; }
    public ProgressValue Value { get; private set; }
    public string? Notes { get; private set; }
    public DateTime CreatedAt { get; private set; }

    // Navigation properties
    public Goal Goal { get; private set; } = null!;

    private ProgressLog()
    {
        // Required for EF Core
    }

    private ProgressLog(
        Guid id,
        Guid goalId,
        Guid userId,
        DateTime logDate,
        ProgressValue value,
        string? notes,
        DateTime createdAt)
    {
        Id = id;
        GoalId = goalId;
        UserId = userId;
        LogDate = logDate;
        Value = value;
        Notes = notes;
        CreatedAt = createdAt;
    }

    public static Result<ProgressLog> Create(
        Guid goalId,
        Guid userId,
        DateTime logDate,
        ProgressValue value,
        string? notes,
        DateTime createdAt)
    {
        if (logDate > DateTime.Today)
        {
            return Result.Failure<ProgressLog>(
                Error.Failure("ProgressLog.InvalidDate", "Progress log date cannot be in the future"));
        }

        if (notes?.Length > 500)
        {
            return Result.Failure<ProgressLog>(
                Error.Failure("ProgressLog.InvalidNotes", "Notes cannot exceed 500 characters"));
        }

        var progressLog = new ProgressLog(
            Guid.NewGuid(),
            goalId,
            userId,
            logDate,
            value,
            notes,
            createdAt);

        progressLog.Raise(new ProgressLoggedDomainEvent(progressLog.GoalId, progressLog.UserId, progressLog.LogDate));

        return Result.Success(progressLog);
    }
}

using SharedKernel;

namespace Domain.Assessments;

public sealed class GeneratedAdvice : Entity
{
    public Guid Id { get; set; }
    public Guid AssessmentId { get; set; }
    public AdviceType Type { get; set; }
    public AdviceCategory Category { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public string? ActionableTask { get; set; }
    public DateTime? TaskDueDate { get; set; }
    public AdviceStatus Status { get; set; }
    public DateTime GeneratedAt { get; set; }
    public DateTime? CompletedAt { get; set; }

    // Navigation property
    public WeeklyAssessment Assessment { get; set; } = null!;

    public static GeneratedAdvice Create(
        Guid assessmentId,
        AdviceType type,
        AdviceCategory category,
        string title,
        string content,
        string? actionableTask = null,
        DateTime? taskDueDate = null)
    {
        var advice = new GeneratedAdvice
        {
            Id = Guid.NewGuid(),
            AssessmentId = assessmentId,
            Type = type,
            Category = category,
            Title = title,
            Content = content,
            ActionableTask = actionableTask,
            TaskDueDate = taskDueDate,
            Status = AdviceStatus.Active,
            GeneratedAt = DateTime.UtcNow
        };

        advice.Raise(new AdviceGeneratedDomainEvent(advice.Id, assessmentId, type, category));
        return advice;
    }

    public void MarkAsCompleted()
    {
        if (Status == AdviceStatus.Completed)
        {
            return; // Already completed
        }

        Status = AdviceStatus.Completed;
        CompletedAt = DateTime.UtcNow;
        Raise(new AdviceCompletedDomainEvent(Id, AssessmentId));
    }

    public void Dismiss()
    {
        if (Status == AdviceStatus.Completed)
        {
            return; // Can't dismiss completed advice
        }

        Status = AdviceStatus.Dismissed;
        Raise(new AdviceDismissedDomainEvent(Id, AssessmentId));
    }

    public void ExpireIfOverdue()
    {
        if (TaskDueDate.HasValue &&
            DateTime.UtcNow > TaskDueDate.Value &&
            Status == AdviceStatus.Active)
        {
            Status = AdviceStatus.Expired;
            Raise(new AdviceExpiredDomainEvent(Id, AssessmentId));
        }
    }

    public bool IsActionable() => !string.IsNullOrEmpty(ActionableTask);
    public bool IsOverdue() => TaskDueDate.HasValue && DateTime.UtcNow > TaskDueDate.Value;
    public bool IsActive() => Status == AdviceStatus.Active;
}
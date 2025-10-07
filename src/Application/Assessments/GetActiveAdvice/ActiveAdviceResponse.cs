using Domain.Assessments;

namespace Application.Assessments.GetActiveAdvice;

public sealed class ActiveAdviceResponse
{
    public Guid Id { get; set; }
    public Guid AssessmentId { get; set; }
    public AdviceType Type { get; set; }
    public AdviceCategory Category { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public string ActionableTask { get; set; } = string.Empty;
    public AdviceStatus Status { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? DueDate { get; set; }
    public DateTime WeekStartDate { get; set; }
    public bool IsOverdue { get; set; }
    public int DaysUntilDue { get; set; }
    public string Priority { get; set; } = string.Empty;
}
using Domain.Assessments;

namespace Application.Assessments.GetAdviceHistory;

public sealed class AdviceHistoryResponse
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
    public DateTime? CompletedAt { get; set; }
    public DateTime? DueDate { get; set; }
    public DateTime WeekStartDate { get; set; }
    public bool IsOverdue { get; set; }
}
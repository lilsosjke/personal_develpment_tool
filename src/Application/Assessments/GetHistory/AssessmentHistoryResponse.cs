using Domain.Assessments;

namespace Application.Assessments.GetHistory;

public sealed class AssessmentHistoryResponse
{
    public Guid Id { get; set; }
    public DateTime WeekStartDate { get; set; }
    public DateTime WeekEndDate { get; set; }
    public AssessmentStatus Status { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    public double? MoodScore { get; set; }
    public List<string> ExtractedThemes { get; set; } = [];
    public int AdviceCount { get; set; }
    public int MessageCount { get; set; }
}
using Domain.Assessments;

namespace Application.Assessments.GetActive;

public sealed class ActiveAssessmentResponse
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public DateTime WeekStartDate { get; set; }
    public AssessmentStatus Status { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    public int MessageCount { get; set; }
    public int ConversationProgress { get; set; }
    public string? LastBotMessage { get; set; }
    public List<string> SuggestedResponses { get; set; } = [];
}
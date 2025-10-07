using Domain.Assessments;

namespace Application.Assessments.Common;

public sealed class ChatbotConversationDto
{
    public Guid AssessmentId { get; set; }
    public AssessmentStatus Status { get; set; }
    public int ConversationProgress { get; set; }
    public string CurrentCategory { get; set; } = string.Empty;
    public List<ConversationMessageDto> Messages { get; set; } = [];
    public bool IsComplete { get; set; }
    public DateTime WeekStartDate { get; set; }
    public DateTime CreatedAt { get; set; }
}

public sealed class ConversationMessageDto
{
    public Guid Id { get; set; }
    public MessageType Type { get; set; }
    public string Content { get; set; } = string.Empty;
    public DateTime Timestamp { get; set; }
    public string? QuestionCategory { get; set; }
    public int SequenceNumber { get; set; }
}
using SharedKernel;

namespace Domain.Assessments;

public sealed class ConversationMessage : Entity
{
    public Guid Id { get; set; }
    public Guid AssessmentId { get; set; }
    public MessageType Type { get; set; }
    public string Content { get; set; } = string.Empty;
    public DateTime Timestamp { get; set; }
    public string? QuestionCategory { get; set; }
    public int SequenceNumber { get; set; }

    public bool IsUserResponse() => Type == MessageType.UserResponse;
    public bool IsBotMessage() => Type == MessageType.BotQuestion || Type == MessageType.BotAcknowledgment;
}
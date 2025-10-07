using Application.Abstractions.Messaging;

namespace Application.Assessments.SendMessage;

public sealed class SendMessageCommand : ICommand<SendMessageResponse>
{
    public Guid AssessmentId { get; set; }
    public Guid UserId { get; set; }
    public string Message { get; set; } = string.Empty;
}

public sealed class SendMessageResponse
{
    public string BotResponse { get; set; } = string.Empty;
    public bool IsAssessmentComplete { get; set; }
    public int ConversationProgress { get; set; }
    public List<string> SuggestedResponses { get; set; } = [];
}
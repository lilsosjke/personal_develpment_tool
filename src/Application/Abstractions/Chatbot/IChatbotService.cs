using Domain.Assessments;

namespace Application.Abstractions.Chatbot;

public interface IChatbotService
{
    /// <summary>
    /// Processes a user message and returns the chatbot's response
    /// </summary>
    Task<ChatbotResponse> ProcessUserMessageAsync(
        WeeklyAssessment assessment,
        string userMessage,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets the initial greeting message for starting an assessment
    /// </summary>
    Task<string> GetGreetingMessageAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets the next question based on conversation progress
    /// </summary>
    Task<string> GetNextQuestionAsync(
        string category,
        List<ConversationMessage> previousMessages,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Determines if the assessment conversation is complete
    /// </summary>
    Task<bool> IsAssessmentCompleteAsync(
        List<ConversationMessage> messages,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Generates an acknowledgment response to user input
    /// </summary>
    Task<string> GenerateAcknowledgmentAsync(
        string userMessage,
        string questionCategory,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets the completion message when assessment is finished
    /// </summary>
    Task<string> GetCompletionMessageAsync(
        AssessmentAnalysis analysis,
        CancellationToken cancellationToken = default);
}

public sealed class ChatbotResponse
{
    public string BotMessage { get; set; } = string.Empty;
    public bool IsQuestionComplete { get; set; }
    public bool IsAssessmentComplete { get; set; }
    public string? NextQuestionCategory { get; set; }
    public List<string> SuggestedResponses { get; set; } = [];
    public int ConversationProgress { get; set; } // Percentage complete
}
using SharedKernel;

namespace Domain.Assessments;

public static class ChatbotErrors
{
    public static readonly Error MessageContentEmpty = Error.Problem(
        "Chatbot.MessageContentEmpty",
        "Message content cannot be empty");

    public static readonly Error MessageTooLong = Error.Problem(
        "Chatbot.MessageTooLong",
        "Message content exceeds maximum length of 2000 characters");

    public static readonly Error InvalidMessageType = Error.Problem(
        "Chatbot.InvalidMessageType",
        "Invalid message type for this operation");

    public static readonly Error ConversationFlowError = Error.Problem(
        "Chatbot.ConversationFlowError",
        "An error occurred in the conversation flow");

    public static readonly Error QuestionGenerationFailed = Error.Problem(
        "Chatbot.QuestionGenerationFailed",
        "Failed to generate the next question in the conversation");

    public static readonly Error ResponseValidationFailed = Error.Problem(
        "Chatbot.ResponseValidationFailed",
        "User response failed validation checks");

    public static Error UnknownQuestionCategory(string category) => Error.Problem(
        "Chatbot.UnknownQuestionCategory",
        $"Unknown question category: '{category}'");

    public static Error ConversationStateInvalid(string expectedState, string actualState) => Error.Problem(
        "Chatbot.ConversationStateInvalid",
        $"Expected conversation state '{expectedState}' but found '{actualState}'");

    public static readonly Error MaxMessagesExceeded = Error.Problem(
        "Chatbot.MaxMessagesExceeded",
        "Maximum number of messages per assessment exceeded");

    public static readonly Error ConversationTimeout = Error.Problem(
        "Chatbot.ConversationTimeout",
        "Conversation has timed out due to inactivity");
}
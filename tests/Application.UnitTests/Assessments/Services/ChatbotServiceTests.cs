using Infrastructure.Chatbot;

namespace Application.UnitTests.Assessments.Services;

public class ChatbotServiceTests : TestBase
{
    private readonly ChatbotService _service;
    private readonly ILogger<ChatbotService> _logger;

    public ChatbotServiceTests()
    {
        _logger = Substitute.For<ILogger<ChatbotService>>();
        _service = new ChatbotService(_logger);
    }

    [Fact]
    public async Task GetGreetingMessageAsync_Should_Return_Greeting()
    {
        // Act
        var result = await _service.GetGreetingMessageAsync(CancellationToken.None);

        // Assert
        result.ShouldNotBeNullOrEmpty();
        result.ShouldContain("weekly");
    }

    [Fact]
    public async Task GetNextQuestionAsync_WithValidCategory_Should_Return_Question()
    {
        // Arrange
        var category = "achievements";
        var previousMessages = new List<ConversationMessage>();

        // Act
        var result = await _service.GetNextQuestionAsync(category, previousMessages, CancellationToken.None);

        // Assert
        result.ShouldNotBeNullOrEmpty();
    }

    [Fact]
    public async Task GetNextQuestionAsync_WithInvalidCategory_Should_Throw_Exception()
    {
        // Arrange
        var invalidCategory = "invalid_category";
        var previousMessages = new List<ConversationMessage>();

        // Act & Assert
        await Should.ThrowAsync<ArgumentException>(
            () => _service.GetNextQuestionAsync(invalidCategory, previousMessages, CancellationToken.None));
    }

    [Fact]
    public async Task IsAssessmentCompleteAsync_WithAllCategories_Should_Return_True()
    {
        // Arrange
        var messages = new List<ConversationMessage>
        {
            ConversationMessage.Create(MessageType.UserResponse, "Great achievements", "achievements"),
            ConversationMessage.Create(MessageType.UserResponse, "Good mood", "mood"),
            ConversationMessage.Create(MessageType.UserResponse, "Some challenges", "challenges"),
            ConversationMessage.Create(MessageType.UserResponse, "Future plans", "future")
        };

        // Act
        var result = await _service.IsAssessmentCompleteAsync(messages, CancellationToken.None);

        // Assert
        result.ShouldBeTrue();
    }

    [Fact]
    public async Task IsAssessmentCompleteAsync_WithMissingCategories_Should_Return_False()
    {
        // Arrange
        var messages = new List<ConversationMessage>
        {
            ConversationMessage.Create(MessageType.UserResponse, "Great achievements", "achievements"),
            ConversationMessage.Create(MessageType.UserResponse, "Good mood", "mood")
            // Missing challenges and future categories
        };

        // Act
        var result = await _service.IsAssessmentCompleteAsync(messages, CancellationToken.None);

        // Assert
        result.ShouldBeFalse();
    }

    [Fact]
    public async Task GenerateAcknowledgmentAsync_WithValidCategory_Should_Return_Acknowledgment()
    {
        // Arrange
        var userMessage = "I had a great week!";
        var category = "achievements";

        // Act
        var result = await _service.GenerateAcknowledgmentAsync(userMessage, category, CancellationToken.None);

        // Assert
        result.ShouldNotBeNullOrEmpty();
    }

    [Fact]
    public async Task GenerateAcknowledgmentAsync_WithInvalidCategory_Should_Return_Default()
    {
        // Arrange
        var userMessage = "Test message";
        var invalidCategory = "invalid";

        // Act
        var result = await _service.GenerateAcknowledgmentAsync(userMessage, invalidCategory, CancellationToken.None);

        // Assert
        result.ShouldBe("Thank you for sharing that with me.");
    }

    [Fact]
    public async Task ProcessUserMessageAsync_WithValidInput_Should_Return_Response()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var assessment = WeeklyAssessment.Create(userId, DateTime.UtcNow.Date);
        assessment.StartAssessment();
        var userMessage = "I accomplished my fitness goals this week!";

        // Act
        var result = await _service.ProcessUserMessageAsync(assessment, userMessage, CancellationToken.None);

        // Assert
        result.ShouldNotBeNull();
        result.BotMessage.ShouldNotBeNullOrEmpty();
        result.ConversationProgress.ShouldBeGreaterThan(0);
        result.SuggestedResponses.ShouldNotBeNull();
    }

    [Fact]
    public async Task ProcessUserMessageAsync_WithCompleteConversation_Should_Mark_Complete()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var assessment = WeeklyAssessment.Create(userId, DateTime.UtcNow.Date);
        assessment.StartAssessment();

        // Add messages for all categories to make it complete
        assessment.AddMessage(MessageType.UserResponse, "Great achievements", "achievements");
        assessment.AddMessage(MessageType.UserResponse, "Good mood", "mood");
        assessment.AddMessage(MessageType.UserResponse, "Some challenges", "challenges");

        var userMessage = "Looking forward to next week";

        // Act
        var result = await _service.ProcessUserMessageAsync(assessment, userMessage, CancellationToken.None);

        // Assert
        result.IsAssessmentComplete.ShouldBeTrue();
        result.ConversationProgress.ShouldBe(100);
    }

    [Fact]
    public async Task GetCompletionMessageAsync_WithAnalysis_Should_Return_Personalized_Message()
    {
        // Arrange
        var analysis = AssessmentAnalysis.Create(
            Guid.NewGuid(),
            8.5, // High mood score
            0.9,
            new List<string> { "exercise", "work" },
            new List<IdentifiedChallenge>(),
            new List<string> { "Completed project successfully" },
            new SentimentAnalysis(0.8, 0.1, 0.1));

        // Act
        var result = await _service.GetCompletionMessageAsync(analysis, CancellationToken.None);

        // Assert
        result.ShouldNotBeNullOrEmpty();
        result.ShouldContain("8.5"); // Should mention the mood score
        result.ShouldContain("Completed project successfully"); // Should mention achievement
    }

    [Theory]
    [InlineData(9.0, "radiating positive energy")]
    [InlineData(7.0, "maintaining a good balance")]
    [InlineData(5.0, "some ups and downs")]
    [InlineData(2.0, "challenging")]
    public async Task GetCompletionMessageAsync_Should_Adapt_To_MoodScore(double moodScore, string expectedPhrase)
    {
        // Arrange
        var analysis = AssessmentAnalysis.Create(
            Guid.NewGuid(),
            moodScore,
            0.8,
            new List<string>(),
            new List<IdentifiedChallenge>(),
            new List<string>(),
            new SentimentAnalysis());

        // Act
        var result = await _service.GetCompletionMessageAsync(analysis, CancellationToken.None);

        // Assert
        result.ShouldContain(expectedPhrase, Case.Insensitive);
    }

    [Fact]
    public async Task ProcessUserMessageAsync_Should_Add_Messages_To_Assessment()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var assessment = WeeklyAssessment.Create(userId, DateTime.UtcNow.Date);
        assessment.StartAssessment();
        var initialMessageCount = assessment.Messages.Count;
        var userMessage = "I had a productive week!";

        // Act
        await _service.ProcessUserMessageAsync(assessment, userMessage, CancellationToken.None);

        // Assert
        assessment.Messages.Count.ShouldBeGreaterThan(initialMessageCount);
        assessment.Messages.ShouldContain(m => m.Content == userMessage && m.Type == MessageType.UserResponse);
        assessment.Messages.ShouldContain(m => m.Type == MessageType.BotAcknowledgment);
    }

    [Fact]
    public async Task ProcessUserMessageAsync_Should_Progress_Through_Categories()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var assessment = WeeklyAssessment.Create(userId, DateTime.UtcNow.Date);
        assessment.StartAssessment();

        // Act - Process messages for each category
        var response1 = await _service.ProcessUserMessageAsync(assessment, "Great achievements", CancellationToken.None);
        var response2 = await _service.ProcessUserMessageAsync(assessment, "Good mood", CancellationToken.None);
        var response3 = await _service.ProcessUserMessageAsync(assessment, "Some challenges", CancellationToken.None);

        // Assert
        response1.ConversationProgress.ShouldBeLessThan(response2.ConversationProgress);
        response2.ConversationProgress.ShouldBeLessThan(response3.ConversationProgress);
        response3.ConversationProgress.ShouldBeLessThan(100); // Not complete yet
    }

    [Fact]
    public async Task GetNextQuestionAsync_Should_Not_Repeat_Asked_Questions()
    {
        // Arrange
        var category = "achievements";
        var previousMessages = new List<ConversationMessage>
        {
            ConversationMessage.Create(MessageType.BotQuestion, "What was your biggest win this week?", category)
        };

        // Act
        var result = await _service.GetNextQuestionAsync(category, previousMessages, CancellationToken.None);

        // Assert
        result.ShouldNotBe("What was your biggest win this week?");
        result.ShouldNotBeNullOrEmpty();
    }
}
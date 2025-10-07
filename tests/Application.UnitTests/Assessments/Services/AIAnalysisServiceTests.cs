using Infrastructure.AI;

namespace Application.UnitTests.Assessments.Services;

public class AIAnalysisServiceTests : TestBase
{
    private readonly AIAnalysisService _service;
    private readonly ILogger<AIAnalysisService> _logger;

    public AIAnalysisServiceTests()
    {
        _logger = Substitute.For<ILogger<AIAnalysisService>>();
        _service = new AIAnalysisService(_logger);
    }

    [Fact]
    public async Task AnalyzeResponsesAsync_WithValidMessages_Should_Return_Analysis()
    {
        // Arrange
        var messages = new List<ConversationMessage>
        {
            ConversationMessage.Create(MessageType.UserResponse, "I had a great week! I accomplished so much.", "achievements"),
            ConversationMessage.Create(MessageType.UserResponse, "I felt happy and energetic most days.", "mood"),
            ConversationMessage.Create(MessageType.UserResponse, "I struggled with time management a bit.", "challenges"),
            ConversationMessage.Create(MessageType.UserResponse, "I want to improve my exercise routine next week.", "future")
        };

        // Act
        var result = await _service.AnalyzeResponsesAsync(messages, CancellationToken.None);

        // Assert
        result.ShouldNotBeNull();
        result.MoodScore.ShouldBeGreaterThan(5.0); // Should be positive due to "great", "happy", "energetic"
        result.ConfidenceLevel.ShouldBeGreaterThan(0.0);
        result.ExtractedThemes.ShouldNotBeEmpty();
        result.Challenges.ShouldNotBeEmpty();
        result.Achievements.ShouldNotBeEmpty();
        result.Sentiment.ShouldNotBeNull();
    }

    [Fact]
    public async Task AnalyzeResponsesAsync_WithNoUserResponses_Should_Throw_Exception()
    {
        // Arrange
        var messages = new List<ConversationMessage>
        {
            ConversationMessage.Create(MessageType.BotQuestion, "How was your week?", "achievements")
        };

        // Act & Assert
        await Should.ThrowAsync<InvalidOperationException>(
            () => _service.AnalyzeResponsesAsync(messages, CancellationToken.None));
    }

    [Fact]
    public async Task CalculateMoodScoreAsync_WithPositiveText_Should_Return_High_Score()
    {
        // Arrange
        var positiveText = "I feel great, happy, and accomplished. This was an excellent week!";

        // Act
        var result = await _service.CalculateMoodScoreAsync(positiveText, CancellationToken.None);

        // Assert
        result.ShouldBeGreaterThan(5.0);
        result.ShouldBeLessOrEqualTo(10.0);
    }

    [Fact]
    public async Task CalculateMoodScoreAsync_WithNegativeText_Should_Return_Low_Score()
    {
        // Arrange
        var negativeText = "I feel terrible, sad, and frustrated. This was an awful week.";

        // Act
        var result = await _service.CalculateMoodScoreAsync(negativeText, CancellationToken.None);

        // Assert
        result.ShouldBeLessThan(5.0);
        result.ShouldBeGreaterOrEqualTo(1.0);
    }

    [Fact]
    public async Task CalculateMoodScoreAsync_WithEmptyText_Should_Return_Neutral_Score()
    {
        // Arrange
        var emptyText = "";

        // Act
        var result = await _service.CalculateMoodScoreAsync(emptyText, CancellationToken.None);

        // Assert
        result.ShouldBe(5.0);
    }

    [Fact]
    public async Task ExtractThemesAsync_WithRelevantText_Should_Return_Themes()
    {
        // Arrange
        var text = "I exercised every day and focused on my health. I also worked on learning new skills.";

        // Act
        var result = await _service.ExtractThemesAsync(text, CancellationToken.None);

        // Assert
        result.ShouldNotBeEmpty();
        result.ShouldContain(theme => theme.Contains("exercise") || theme.Contains("health") || theme.Contains("learning"));
    }

    [Fact]
    public async Task AnalyzeSentimentAsync_WithPositiveText_Should_Return_Positive_Sentiment()
    {
        // Arrange
        var positiveText = "I'm so happy and excited about my progress!";

        // Act
        var result = await _service.AnalyzeSentimentAsync(positiveText, CancellationToken.None);

        // Assert
        result.ShouldNotBeNull();
        result.Positive.ShouldBeGreaterThan(result.Negative);
    }

    [Fact]
    public async Task IdentifyChallengesAsync_WithChallengeText_Should_Return_Challenges()
    {
        // Arrange
        var challengeText = "I struggled with time management and had trouble staying motivated.";

        // Act
        var result = await _service.IdentifyChallengesAsync(challengeText, CancellationToken.None);

        // Assert
        result.ShouldNotBeEmpty();
        result.ShouldContain(c => c.Category == ChallengeCategory.TimeManagement || c.Category == ChallengeCategory.Motivation);
    }

    [Fact]
    public async Task GenerateAdviceAsync_WithAnalysis_Should_Return_Relevant_Advice()
    {
        // Arrange
        var assessmentId = Guid.NewGuid();
        var analysis = AssessmentAnalysis.Create(
            assessmentId,
            7.5, // High mood score
            0.8,
            new List<string> { "exercise", "work" },
            new List<IdentifiedChallenge>
            {
                new IdentifiedChallenge("Time management issues", ChallengeCategory.TimeManagement, 0.7)
            },
            new List<string> { "Completed project successfully" },
            new SentimentAnalysis(0.7, 0.2, 0.1));

        // Act
        var result = await _service.GenerateAdviceAsync(analysis, assessmentId, CancellationToken.None);

        // Assert
        result.ShouldNotBeEmpty();
        result.Count.ShouldBeLessOrEqualTo(5); // Should limit to top 5
        result.ShouldContain(a => a.Category == AdviceCategory.Mood); // Should have mood advice for high score
        result.ShouldContain(a => a.Category == AdviceCategory.Productivity); // Should have advice for time management challenge
    }

    [Theory]
    [InlineData("I accomplished my goals", true)]
    [InlineData("I failed to meet expectations", false)]
    [InlineData("Just a regular day", false)]
    public async Task ExtractAchievementsAsync_Should_Identify_Achievements_Correctly(string text, bool shouldHaveAchievements)
    {
        // Arrange & Act
        var messages = new List<ConversationMessage>
        {
            ConversationMessage.Create(MessageType.UserResponse, text, "achievements")
        };

        var result = await _service.AnalyzeResponsesAsync(messages, CancellationToken.None);

        // Assert
        if (shouldHaveAchievements)
        {
            result.Achievements.ShouldNotBeEmpty();
        }
        else
        {
            result.Achievements.ShouldBeEmpty();
        }
    }

    [Fact]
    public async Task GenerateAdviceAsync_WithLowMoodScore_Should_Include_SelfCare_Advice()
    {
        // Arrange
        var assessmentId = Guid.NewGuid();
        var analysis = AssessmentAnalysis.Create(
            assessmentId,
            2.5, // Low mood score
            0.6,
            new List<string>(),
            new List<IdentifiedChallenge>(),
            new List<string>(),
            new SentimentAnalysis(0.1, 0.3, 0.6));

        // Act
        var result = await _service.GenerateAdviceAsync(analysis, assessmentId, CancellationToken.None);

        // Assert
        result.ShouldNotBeEmpty();
        result.ShouldContain(a => a.Category == AdviceCategory.Mood && a.Type == AdviceType.ActionableTask);
    }

    [Fact]
    public async Task GenerateAdviceAsync_WithAchievements_Should_Include_Motivational_Advice()
    {
        // Arrange
        var assessmentId = Guid.NewGuid();
        var analysis = AssessmentAnalysis.Create(
            assessmentId,
            8.0,
            0.9,
            new List<string>(),
            new List<IdentifiedChallenge>(),
            new List<string> { "Completed marathon training" },
            new SentimentAnalysis(0.8, 0.1, 0.1));

        // Act
        var result = await _service.GenerateAdviceAsync(analysis, assessmentId, CancellationToken.None);

        // Assert
        result.ShouldNotBeEmpty();
        result.ShouldContain(a => a.Type == AdviceType.MotivationalTip);
    }
}
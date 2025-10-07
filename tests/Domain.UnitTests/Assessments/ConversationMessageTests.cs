namespace Domain.UnitTests.Assessments;

public class ConversationMessageTests
{
    [Fact]
    public void ConversationMessage_Should_Set_Properties_Correctly()
    {
        // Arrange
        var id = Guid.NewGuid();
        var assessmentId = Guid.NewGuid();
        var type = MessageType.UserResponse;
        var content = "I had a great week working on my goals!";
        var timestamp = DateTime.UtcNow;
        var questionCategory = "achievements";
        var sequenceNumber = 5;

        // Act
        var message = new ConversationMessage
        {
            Id = id,
            AssessmentId = assessmentId,
            Type = type,
            Content = content,
            Timestamp = timestamp,
            QuestionCategory = questionCategory,
            SequenceNumber = sequenceNumber
        };

        // Assert
        message.Id.ShouldBe(id);
        message.AssessmentId.ShouldBe(assessmentId);
        message.Type.ShouldBe(type);
        message.Content.ShouldBe(content);
        message.Timestamp.ShouldBe(timestamp);
        message.QuestionCategory.ShouldBe(questionCategory);
        message.SequenceNumber.ShouldBe(sequenceNumber);
    }

    [Theory]
    [InlineData(MessageType.UserResponse, true)]
    [InlineData(MessageType.BotQuestion, false)]
    [InlineData(MessageType.BotAcknowledgment, false)]
    public void IsUserResponse_Should_Return_Correct_Result(MessageType messageType, bool expectedResult)
    {
        // Arrange
        var message = new ConversationMessage
        {
            Type = messageType,
            Content = "Test message"
        };

        // Act
        var result = message.IsUserResponse();

        // Assert
        result.ShouldBe(expectedResult);
    }

    [Theory]
    [InlineData(MessageType.BotQuestion, true)]
    [InlineData(MessageType.BotAcknowledgment, true)]
    [InlineData(MessageType.UserResponse, false)]
    public void IsBotMessage_Should_Return_Correct_Result(MessageType messageType, bool expectedResult)
    {
        // Arrange
        var message = new ConversationMessage
        {
            Type = messageType,
            Content = "Test message"
        };

        // Act
        var result = message.IsBotMessage();

        // Assert
        result.ShouldBe(expectedResult);
    }

    [Fact]
    public void ConversationMessage_With_Null_QuestionCategory_Should_Work()
    {
        // Arrange & Act
        var message = new ConversationMessage
        {
            Id = Guid.NewGuid(),
            AssessmentId = Guid.NewGuid(),
            Type = MessageType.BotAcknowledgment,
            Content = "Thank you for sharing that.",
            Timestamp = DateTime.UtcNow,
            QuestionCategory = null, // This should be allowed
            SequenceNumber = 1
        };

        // Assert
        message.QuestionCategory.ShouldBeNull();
    }

    [Fact]
    public void ConversationMessage_Should_Allow_Empty_Content()
    {
        // Arrange & Act
        var message = new ConversationMessage
        {
            Id = Guid.NewGuid(),
            AssessmentId = Guid.NewGuid(),
            Type = MessageType.UserResponse,
            Content = string.Empty,
            Timestamp = DateTime.UtcNow,
            SequenceNumber = 1
        };

        // Assert
        message.Content.ShouldBe(string.Empty);
    }

    [Fact]
    public void ConversationMessage_Should_Handle_Long_Content()
    {
        // Arrange
        var longContent = new string('A', 2000); // 2000 characters

        // Act
        var message = new ConversationMessage
        {
            Id = Guid.NewGuid(),
            AssessmentId = Guid.NewGuid(),
            Type = MessageType.UserResponse,
            Content = longContent,
            Timestamp = DateTime.UtcNow,
            SequenceNumber = 1
        };

        // Assert
        message.Content.ShouldBe(longContent);
        message.Content.Length.ShouldBe(2000);
    }

    [Theory]
    [InlineData("achievements")]
    [InlineData("mood")]
    [InlineData("challenges")]
    [InlineData("future")]
    [InlineData("")]
    [InlineData(null)]
    public void ConversationMessage_Should_Handle_Various_QuestionCategories(string? questionCategory)
    {
        // Arrange & Act
        var message = new ConversationMessage
        {
            Id = Guid.NewGuid(),
            AssessmentId = Guid.NewGuid(),
            Type = MessageType.UserResponse,
            Content = "Test content",
            Timestamp = DateTime.UtcNow,
            QuestionCategory = questionCategory,
            SequenceNumber = 1
        };

        // Assert
        message.QuestionCategory.ShouldBe(questionCategory);
    }

    [Fact]
    public void ConversationMessage_Should_Preserve_Timestamp_Precision()
    {
        // Arrange
        var preciseTimestamp = new DateTime(2024, 12, 5, 14, 30, 45, 123, DateTimeKind.Utc);

        // Act
        var message = new ConversationMessage
        {
            Id = Guid.NewGuid(),
            AssessmentId = Guid.NewGuid(),
            Type = MessageType.UserResponse,
            Content = "Test message",
            Timestamp = preciseTimestamp,
            SequenceNumber = 1
        };

        // Assert
        message.Timestamp.ShouldBe(preciseTimestamp);
        message.Timestamp.Millisecond.ShouldBe(123);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(10)]
    [InlineData(100)]
    [InlineData(int.MaxValue)]
    public void ConversationMessage_Should_Handle_Various_SequenceNumbers(int sequenceNumber)
    {
        // Arrange & Act
        var message = new ConversationMessage
        {
            Id = Guid.NewGuid(),
            AssessmentId = Guid.NewGuid(),
            Type = MessageType.UserResponse,
            Content = "Test message",
            Timestamp = DateTime.UtcNow,
            SequenceNumber = sequenceNumber
        };

        // Assert
        message.SequenceNumber.ShouldBe(sequenceNumber);
    }
}
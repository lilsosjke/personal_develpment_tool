namespace Domain.UnitTests.Assessments;

public class WeeklyAssessmentTests
{
    [Fact]
    public void Create_WeeklyAssessment_Should_Set_Properties_Correctly()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var weekStartDate = DateTime.UtcNow.Date.AddDays(-(int)DateTime.UtcNow.DayOfWeek + 1); // Monday

        // Act
        var assessment = WeeklyAssessment.Create(userId, weekStartDate);

        // Assert
        assessment.Id.ShouldNotBe(Guid.Empty);
        assessment.UserId.ShouldBe(userId);
        assessment.WeekStartDate.ShouldBe(weekStartDate.Date);
        assessment.Status.ShouldBe(AssessmentStatus.Pending);
        assessment.CreatedAt.ShouldBeInRange(DateTime.UtcNow.AddSeconds(-1), DateTime.UtcNow.AddSeconds(1));
        assessment.CompletedAt.ShouldBeNull();
        assessment.Messages.ShouldBeEmpty();
        assessment.Analysis.ShouldBeNull();
        assessment.Advice.ShouldBeEmpty();
    }

    [Fact]
    public void Create_WeeklyAssessment_Should_Raise_WeeklyAssessmentCreatedDomainEvent()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var weekStartDate = DateTime.UtcNow.Date;

        // Act
        var assessment = WeeklyAssessment.Create(userId, weekStartDate);

        // Assert
        assessment.DomainEvents.ShouldHaveSingleItem();
        var domainEvent = assessment.DomainEvents.First();
        domainEvent.ShouldBeOfType<WeeklyAssessmentCreatedDomainEvent>();

        var createdEvent = (WeeklyAssessmentCreatedDomainEvent)domainEvent;
        createdEvent.AssessmentId.ShouldBe(assessment.Id);
        createdEvent.UserId.ShouldBe(userId);
        createdEvent.WeekStartDate.ShouldBe(weekStartDate);
    }

    [Fact]
    public void StartAssessment_Should_Change_Status_To_InProgress()
    {
        // Arrange
        var assessment = WeeklyAssessment.Create(Guid.NewGuid(), DateTime.UtcNow.Date);
        assessment.ClearDomainEvents();

        // Act
        assessment.StartAssessment();

        // Assert
        assessment.Status.ShouldBe(AssessmentStatus.InProgress);
    }

    [Fact]
    public void StartAssessment_Should_Raise_WeeklyAssessmentStartedDomainEvent()
    {
        // Arrange
        var assessment = WeeklyAssessment.Create(Guid.NewGuid(), DateTime.UtcNow.Date);
        assessment.ClearDomainEvents();

        // Act
        assessment.StartAssessment();

        // Assert
        assessment.DomainEvents.ShouldHaveSingleItem();
        var domainEvent = assessment.DomainEvents.First();
        domainEvent.ShouldBeOfType<WeeklyAssessmentStartedDomainEvent>();

        var startedEvent = (WeeklyAssessmentStartedDomainEvent)domainEvent;
        startedEvent.AssessmentId.ShouldBe(assessment.Id);
        startedEvent.UserId.ShouldBe(assessment.UserId);
    }

    [Fact]
    public void StartAssessment_When_Not_Pending_Should_Throw_InvalidOperationException()
    {
        // Arrange
        var assessment = WeeklyAssessment.Create(Guid.NewGuid(), DateTime.UtcNow.Date);
        assessment.StartAssessment(); // Already started

        // Act & Assert
        Should.Throw<InvalidOperationException>(() => assessment.StartAssessment())
            .Message.ShouldContain("InProgress");
    }

    [Fact]
    public void AddMessage_Should_Add_Message_To_Collection()
    {
        // Arrange
        var assessment = WeeklyAssessment.Create(Guid.NewGuid(), DateTime.UtcNow.Date);
        assessment.StartAssessment();
        assessment.ClearDomainEvents();

        var messageType = MessageType.UserResponse;
        var content = "I had a great week!";
        var questionCategory = "achievements";

        // Act
        assessment.AddMessage(messageType, content, questionCategory);

        // Assert
        assessment.Messages.ShouldHaveSingleItem();
        var message = assessment.Messages.First();
        message.Type.ShouldBe(messageType);
        message.Content.ShouldBe(content);
        message.QuestionCategory.ShouldBe(questionCategory);
        message.SequenceNumber.ShouldBe(1);
        message.AssessmentId.ShouldBe(assessment.Id);
    }

    [Fact]
    public void AddMessage_Should_Raise_ConversationMessageAddedDomainEvent()
    {
        // Arrange
        var assessment = WeeklyAssessment.Create(Guid.NewGuid(), DateTime.UtcNow.Date);
        assessment.StartAssessment();
        assessment.ClearDomainEvents();

        // Act
        assessment.AddMessage(MessageType.UserResponse, "Test message");

        // Assert
        assessment.DomainEvents.ShouldHaveSingleItem();
        var domainEvent = assessment.DomainEvents.First();
        domainEvent.ShouldBeOfType<ConversationMessageAddedDomainEvent>();

        var messageEvent = (ConversationMessageAddedDomainEvent)domainEvent;
        messageEvent.AssessmentId.ShouldBe(assessment.Id);
        messageEvent.UserId.ShouldBe(assessment.UserId);
        messageEvent.MessageType.ShouldBe(MessageType.UserResponse);
    }

    [Fact]
    public void AddMessage_When_Not_InProgress_Should_Throw_InvalidOperationException()
    {
        // Arrange
        var assessment = WeeklyAssessment.Create(Guid.NewGuid(), DateTime.UtcNow.Date);
        // Don't start assessment

        // Act & Assert
        Should.Throw<InvalidOperationException>(() =>
            assessment.AddMessage(MessageType.UserResponse, "Test"))
            .Message.ShouldContain("InProgress");
    }

    [Fact]
    public void AddMessage_Should_Increment_Sequence_Number()
    {
        // Arrange
        var assessment = WeeklyAssessment.Create(Guid.NewGuid(), DateTime.UtcNow.Date);
        assessment.StartAssessment();

        // Act
        assessment.AddMessage(MessageType.BotQuestion, "First message");
        assessment.AddMessage(MessageType.UserResponse, "Second message");
        assessment.AddMessage(MessageType.BotAcknowledgment, "Third message");

        // Assert
        assessment.Messages.Count.ShouldBe(3);
        assessment.Messages[0].SequenceNumber.ShouldBe(1);
        assessment.Messages[1].SequenceNumber.ShouldBe(2);
        assessment.Messages[2].SequenceNumber.ShouldBe(3);
    }

    [Fact]
    public void CompleteAssessment_Should_Set_Status_And_CompletedAt()
    {
        // Arrange
        var assessment = WeeklyAssessment.Create(Guid.NewGuid(), DateTime.UtcNow.Date);
        assessment.StartAssessment();

        var analysis = AssessmentAnalysis.Create(
            assessment.Id, 7.5, 0.8,
            new List<string> { "exercise", "work" },
            new List<IdentifiedChallenge>(),
            new List<string> { "completed project" },
            new SentimentAnalysis(0.7, 0.2, 0.1));

        var advice = new List<GeneratedAdvice>
        {
            GeneratedAdvice.Create(assessment.Id, AdviceType.ActionableTask,
                AdviceCategory.Health, "Exercise More", "Try to exercise daily",
                "Go for a 30-minute walk", DateTime.UtcNow.AddDays(1))
        };

        assessment.ClearDomainEvents();

        // Act
        assessment.CompleteAssessment(analysis, advice);

        // Assert
        assessment.Status.ShouldBe(AssessmentStatus.Completed);
        assessment.CompletedAt.ShouldNotBeNull();
        assessment.CompletedAt.ShouldBeInRange(DateTime.UtcNow.AddSeconds(-1), DateTime.UtcNow.AddSeconds(1));
        assessment.Analysis.ShouldBe(analysis);
        assessment.Advice.ShouldBe(advice);
    }

    [Fact]
    public void CompleteAssessment_Should_Raise_WeeklyAssessmentCompletedDomainEvent()
    {
        // Arrange
        var assessment = WeeklyAssessment.Create(Guid.NewGuid(), DateTime.UtcNow.Date);
        assessment.StartAssessment();

        var analysis = AssessmentAnalysis.Create(
            assessment.Id, 6.0, 0.7,
            new List<string>(), new List<IdentifiedChallenge>(),
            new List<string>(), new SentimentAnalysis());

        assessment.ClearDomainEvents();

        // Act
        assessment.CompleteAssessment(analysis, new List<GeneratedAdvice>());

        // Assert
        assessment.DomainEvents.ShouldHaveSingleItem();
        var domainEvent = assessment.DomainEvents.First();
        domainEvent.ShouldBeOfType<WeeklyAssessmentCompletedDomainEvent>();

        var completedEvent = (WeeklyAssessmentCompletedDomainEvent)domainEvent;
        completedEvent.AssessmentId.ShouldBe(assessment.Id);
        completedEvent.UserId.ShouldBe(assessment.UserId);
        completedEvent.MoodScore.ShouldBe(6.0);
    }

    [Fact]
    public void CompleteAssessment_When_Not_InProgress_Should_Throw_InvalidOperationException()
    {
        // Arrange
        var assessment = WeeklyAssessment.Create(Guid.NewGuid(), DateTime.UtcNow.Date);
        // Don't start assessment

        var analysis = AssessmentAnalysis.Create(
            assessment.Id, 5.0, 0.5,
            new List<string>(), new List<IdentifiedChallenge>(),
            new List<string>(), new SentimentAnalysis());

        // Act & Assert
        Should.Throw<InvalidOperationException>(() =>
            assessment.CompleteAssessment(analysis, new List<GeneratedAdvice>()))
            .Message.ShouldContain("InProgress");
    }

    [Fact]
    public void ExpireAssessment_Should_Set_Status_To_Expired()
    {
        // Arrange
        var assessment = WeeklyAssessment.Create(Guid.NewGuid(), DateTime.UtcNow.Date);
        assessment.ClearDomainEvents();

        // Act
        assessment.ExpireAssessment();

        // Assert
        assessment.Status.ShouldBe(AssessmentStatus.Expired);
    }

    [Fact]
    public void ExpireAssessment_Should_Raise_WeeklyAssessmentExpiredDomainEvent()
    {
        // Arrange
        var assessment = WeeklyAssessment.Create(Guid.NewGuid(), DateTime.UtcNow.Date);
        assessment.ClearDomainEvents();

        // Act
        assessment.ExpireAssessment();

        // Assert
        assessment.DomainEvents.ShouldHaveSingleItem();
        var domainEvent = assessment.DomainEvents.First();
        domainEvent.ShouldBeOfType<WeeklyAssessmentExpiredDomainEvent>();

        var expiredEvent = (WeeklyAssessmentExpiredDomainEvent)domainEvent;
        expiredEvent.AssessmentId.ShouldBe(assessment.Id);
        expiredEvent.UserId.ShouldBe(assessment.UserId);
    }

    [Fact]
    public void ExpireAssessment_When_Already_Completed_Should_Not_Change_Status()
    {
        // Arrange
        var assessment = WeeklyAssessment.Create(Guid.NewGuid(), DateTime.UtcNow.Date);
        assessment.StartAssessment();

        var analysis = AssessmentAnalysis.Create(
            assessment.Id, 5.0, 0.5,
            new List<string>(), new List<IdentifiedChallenge>(),
            new List<string>(), new SentimentAnalysis());

        assessment.CompleteAssessment(analysis, new List<GeneratedAdvice>());
        assessment.ClearDomainEvents();

        // Act
        assessment.ExpireAssessment();

        // Assert
        assessment.Status.ShouldBe(AssessmentStatus.Completed); // Should remain completed
        assessment.DomainEvents.ShouldBeEmpty(); // No event should be raised
    }

    [Fact]
    public void IsExpired_Should_Return_True_When_Assessment_Is_Old()
    {
        // Arrange
        var oldWeekStart = DateTime.UtcNow.Date.AddDays(-21); // 3 weeks ago
        var assessment = WeeklyAssessment.Create(Guid.NewGuid(), oldWeekStart);

        // Act
        var isExpired = assessment.IsExpired();

        // Assert
        isExpired.ShouldBeTrue();
    }

    [Fact]
    public void IsExpired_Should_Return_False_When_Assessment_Is_Recent()
    {
        // Arrange
        var recentWeekStart = DateTime.UtcNow.Date.AddDays(-7); // 1 week ago
        var assessment = WeeklyAssessment.Create(Guid.NewGuid(), recentWeekStart);

        // Act
        var isExpired = assessment.IsExpired();

        // Assert
        isExpired.ShouldBeFalse();
    }

    [Fact]
    public void IsExpired_Should_Return_False_When_Assessment_Is_Completed()
    {
        // Arrange
        var oldWeekStart = DateTime.UtcNow.Date.AddDays(-21); // 3 weeks ago
        var assessment = WeeklyAssessment.Create(Guid.NewGuid(), oldWeekStart);
        assessment.StartAssessment();

        var analysis = AssessmentAnalysis.Create(
            assessment.Id, 5.0, 0.5,
            new List<string>(), new List<IdentifiedChallenge>(),
            new List<string>(), new SentimentAnalysis());

        assessment.CompleteAssessment(analysis, new List<GeneratedAdvice>());

        // Act
        var isExpired = assessment.IsExpired();

        // Assert
        isExpired.ShouldBeFalse(); // Completed assessments don't expire
    }

    [Fact]
    public void GetUserResponses_Should_Return_Only_User_Response_Messages()
    {
        // Arrange
        var assessment = WeeklyAssessment.Create(Guid.NewGuid(), DateTime.UtcNow.Date);
        assessment.StartAssessment();

        assessment.AddMessage(MessageType.BotQuestion, "How was your week?");
        assessment.AddMessage(MessageType.UserResponse, "It was great!");
        assessment.AddMessage(MessageType.BotAcknowledgment, "That's wonderful!");
        assessment.AddMessage(MessageType.UserResponse, "I accomplished a lot.");

        // Act
        var userResponses = assessment.GetUserResponses();

        // Assert
        userResponses.Count.ShouldBe(2);
        userResponses.All(m => m.Type == MessageType.UserResponse).ShouldBeTrue();
        userResponses[0].Content.ShouldBe("It was great!");
        userResponses[1].Content.ShouldBe("I accomplished a lot.");
    }
}
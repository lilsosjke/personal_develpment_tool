using Application.Assessments.SendMessage;

namespace Application.UnitTests.Assessments.Commands;

public class SendMessageCommandHandlerTests : TestBase
{
    [Fact]
    public async Task Handle_ValidCommand_Should_Return_Success()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var assessmentId = Guid.NewGuid();
        var assessment = WeeklyAssessment.Create(userId, DateTime.UtcNow.Date);
        assessment.StartAssessment();

        var context = CreateDbContext();
        var userContext = CreateUserContext(userId);
        var chatbotService = Substitute.For<IChatbotService>();

        // Setup assessment exists
        context.WeeklyAssessments
            .Include(Arg.Any<string>())
            .Returns(new[] { assessment }.AsQueryable());

        // Setup chatbot response
        var chatbotResponse = new ChatbotResponse
        {
            BotMessage = "That's great to hear!",
            IsAssessmentComplete = false,
            ConversationProgress = 25,
            SuggestedResponses = new List<string> { "Yes", "No", "Maybe" }
        };

        chatbotService.ProcessUserMessageAsync(assessment, "I had a great week!", Arg.Any<CancellationToken>())
            .Returns(chatbotResponse);

        var handler = new SendMessageCommandHandler(context, userContext, chatbotService);
        var command = new SendMessageCommand
        {
            AssessmentId = assessmentId,
            UserId = userId,
            Message = "I had a great week!"
        };

        // Act
        var result = await handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.BotResponse.ShouldBe("That's great to hear!");
        result.Value.IsAssessmentComplete.ShouldBeFalse();
        result.Value.ConversationProgress.ShouldBe(25);
        result.Value.SuggestedResponses.ShouldBe(chatbotResponse.SuggestedResponses);

        await chatbotService.Received(1).ProcessUserMessageAsync(assessment, "I had a great week!", Arg.Any<CancellationToken>());
        await context.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_UnauthorizedUser_Should_Return_Failure()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var differentUserId = Guid.NewGuid();
        var assessmentId = Guid.NewGuid();

        var context = CreateDbContext();
        var userContext = CreateUserContext(differentUserId);
        var chatbotService = Substitute.For<IChatbotService>();

        var handler = new SendMessageCommandHandler(context, userContext, chatbotService);
        var command = new SendMessageCommand
        {
            AssessmentId = assessmentId,
            UserId = userId,
            Message = "Test message"
        };

        // Act
        var result = await handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.Code.ShouldBe("Users.Unauthorized");
        await chatbotService.DidNotReceive().ProcessUserMessageAsync(Arg.Any<WeeklyAssessment>(), Arg.Any<string>(), Arg.Any<CancellationToken>());
        await context.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_AssessmentNotFound_Should_Return_Failure()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var assessmentId = Guid.NewGuid();

        var context = CreateDbContext();
        var userContext = CreateUserContext(userId);
        var chatbotService = Substitute.For<IChatbotService>();

        // Setup no assessment found
        context.WeeklyAssessments
            .Include(Arg.Any<string>())
            .Returns(new WeeklyAssessment[0].AsQueryable());

        var handler = new SendMessageCommandHandler(context, userContext, chatbotService);
        var command = new SendMessageCommand
        {
            AssessmentId = assessmentId,
            UserId = userId,
            Message = "Test message"
        };

        // Act
        var result = await handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.Code.ShouldBe("Assessments.NotFound");
        await chatbotService.DidNotReceive().ProcessUserMessageAsync(Arg.Any<WeeklyAssessment>(), Arg.Any<string>(), Arg.Any<CancellationToken>());
        await context.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_AssessmentNotInProgress_Should_Return_Failure()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var assessmentId = Guid.NewGuid();
        var assessment = WeeklyAssessment.Create(userId, DateTime.UtcNow.Date);
        // Don't start assessment - it should be in Pending status

        var context = CreateDbContext();
        var userContext = CreateUserContext(userId);
        var chatbotService = Substitute.For<IChatbotService>();

        // Setup assessment exists but not in progress
        context.WeeklyAssessments
            .Include(Arg.Any<string>())
            .Returns(new[] { assessment }.AsQueryable());

        var handler = new SendMessageCommandHandler(context, userContext, chatbotService);
        var command = new SendMessageCommand
        {
            AssessmentId = assessmentId,
            UserId = userId,
            Message = "Test message"
        };

        // Act
        var result = await handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.Code.ShouldBe("Assessments.AssessmentNotInProgress");
        await chatbotService.DidNotReceive().ProcessUserMessageAsync(Arg.Any<WeeklyAssessment>(), Arg.Any<string>(), Arg.Any<CancellationToken>());
        await context.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public async Task Handle_EmptyMessage_Should_Return_Failure(string? message)
    {
        // Arrange
        var userId = Guid.NewGuid();
        var assessmentId = Guid.NewGuid();

        var context = CreateDbContext();
        var userContext = CreateUserContext(userId);
        var chatbotService = Substitute.For<IChatbotService>();

        var handler = new SendMessageCommandHandler(context, userContext, chatbotService);
        var command = new SendMessageCommand
        {
            AssessmentId = assessmentId,
            UserId = userId,
            Message = message!
        };

        // Act
        var result = await handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.Code.ShouldBe("Chatbot.MessageContentEmpty");
        await chatbotService.DidNotReceive().ProcessUserMessageAsync(Arg.Any<WeeklyAssessment>(), Arg.Any<string>(), Arg.Any<CancellationToken>());
        await context.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_MessageTooLong_Should_Return_Failure()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var assessmentId = Guid.NewGuid();
        var longMessage = new string('A', 2001); // Exceeds 2000 character limit

        var context = CreateDbContext();
        var userContext = CreateUserContext(userId);
        var chatbotService = Substitute.For<IChatbotService>();

        var handler = new SendMessageCommandHandler(context, userContext, chatbotService);
        var command = new SendMessageCommand
        {
            AssessmentId = assessmentId,
            UserId = userId,
            Message = longMessage
        };

        // Act
        var result = await handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.Code.ShouldBe("Chatbot.MessageTooLong");
        await chatbotService.DidNotReceive().ProcessUserMessageAsync(Arg.Any<WeeklyAssessment>(), Arg.Any<string>(), Arg.Any<CancellationToken>());
        await context.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_AssessmentOwnedByDifferentUser_Should_Return_Failure()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var differentUserId = Guid.NewGuid();
        var assessmentId = Guid.NewGuid();
        var assessment = WeeklyAssessment.Create(differentUserId, DateTime.UtcNow.Date); // Different user
        assessment.StartAssessment();

        var context = CreateDbContext();
        var userContext = CreateUserContext(userId);
        var chatbotService = Substitute.For<IChatbotService>();

        // Setup assessment exists but belongs to different user
        context.WeeklyAssessments
            .Include(Arg.Any<string>())
            .Returns(new[] { assessment }.AsQueryable());

        var handler = new SendMessageCommandHandler(context, userContext, chatbotService);
        var command = new SendMessageCommand
        {
            AssessmentId = assessmentId,
            UserId = userId,
            Message = "Test message"
        };

        // Act
        var result = await handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.Code.ShouldBe("Users.Unauthorized");
        await chatbotService.DidNotReceive().ProcessUserMessageAsync(Arg.Any<WeeklyAssessment>(), Arg.Any<string>(), Arg.Any<CancellationToken>());
        await context.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }
}
using Application.Assessments.GetActive;

namespace Application.UnitTests.Assessments.Queries;

public class GetActiveAssessmentQueryHandlerTests : TestBase
{
    [Fact]
    public async Task Handle_ValidQuery_With_ActiveAssessment_Should_Return_Success()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var assessment = WeeklyAssessment.Create(userId, DateTime.UtcNow.Date);
        assessment.StartAssessment();
        assessment.AddMessage(MessageType.BotQuestion, "How was your week?", "achievements");
        assessment.AddMessage(MessageType.UserResponse, "It was great!", "achievements");

        var context = CreateDbContext();
        var userContext = CreateUserContext(userId);
        var chatbotService = Substitute.For<IChatbotService>();

        // Setup assessment exists
        context.WeeklyAssessments
            .Include(Arg.Any<string>())
            .Returns(new[] { assessment }.AsQueryable());

        var handler = new GetActiveAssessmentQueryHandler(context, userContext, chatbotService);
        var query = new GetActiveAssessmentQuery(userId);

        // Act
        var result = await handler.Handle(query, CancellationToken.None);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.ShouldNotBeNull();
        result.Value!.Id.ShouldBe(assessment.Id);
        result.Value.UserId.ShouldBe(userId);
        result.Value.Status.ShouldBe(AssessmentStatus.InProgress);
        result.Value.MessageCount.ShouldBe(2);
        result.Value.ConversationProgress.ShouldBeGreaterThan(0);
    }

    [Fact]
    public async Task Handle_ValidQuery_With_NoActiveAssessment_Should_Return_Null()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var context = CreateDbContext();
        var userContext = CreateUserContext(userId);
        var chatbotService = Substitute.For<IChatbotService>();

        // Setup no active assessments
        context.WeeklyAssessments
            .Include(Arg.Any<string>())
            .Returns(new WeeklyAssessment[0].AsQueryable());

        var handler = new GetActiveAssessmentQueryHandler(context, userContext, chatbotService);
        var query = new GetActiveAssessmentQuery(userId);

        // Act
        var result = await handler.Handle(query, CancellationToken.None);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.ShouldBeNull();
    }

    [Fact]
    public async Task Handle_UnauthorizedUser_Should_Return_Failure()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var differentUserId = Guid.NewGuid();

        var context = CreateDbContext();
        var userContext = CreateUserContext(differentUserId);
        var chatbotService = Substitute.For<IChatbotService>();

        var handler = new GetActiveAssessmentQueryHandler(context, userContext, chatbotService);
        var query = new GetActiveAssessmentQuery(userId);

        // Act
        var result = await handler.Handle(query, CancellationToken.None);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.Code.ShouldBe("Users.Unauthorized");
    }

    [Fact]
    public async Task Handle_ValidQuery_Should_Calculate_Progress_Correctly()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var assessment = WeeklyAssessment.Create(userId, DateTime.UtcNow.Date);
        assessment.StartAssessment();

        // Add responses for 2 out of 4 categories
        assessment.AddMessage(MessageType.UserResponse, "Great achievements", "achievements");
        assessment.AddMessage(MessageType.UserResponse, "Feeling good", "mood");

        var context = CreateDbContext();
        var userContext = CreateUserContext(userId);
        var chatbotService = Substitute.For<IChatbotService>();

        context.WeeklyAssessments.Include(Arg.Any<string>()).Returns(new[] { assessment }.AsQueryable());

        var handler = new GetActiveAssessmentQueryHandler(context, userContext, chatbotService);
        var query = new GetActiveAssessmentQuery(userId);

        // Act
        var result = await handler.Handle(query, CancellationToken.None);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.ShouldNotBeNull();
        result.Value!.ConversationProgress.ShouldBe(50); // 2 out of 4 categories = 50%
    }

    [Fact]
    public async Task Handle_ValidQuery_Should_Return_LastBotMessage()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var assessment = WeeklyAssessment.Create(userId, DateTime.UtcNow.Date);
        assessment.StartAssessment();

        assessment.AddMessage(MessageType.BotQuestion, "How was your week?");
        assessment.AddMessage(MessageType.UserResponse, "Great!");
        assessment.AddMessage(MessageType.BotAcknowledgment, "That's wonderful to hear!");

        var context = CreateDbContext();
        var userContext = CreateUserContext(userId);
        var chatbotService = Substitute.For<IChatbotService>();

        context.WeeklyAssessments.Include(Arg.Any<string>()).Returns(new[] { assessment }.AsQueryable());

        var handler = new GetActiveAssessmentQueryHandler(context, userContext, chatbotService);
        var query = new GetActiveAssessmentQuery(userId);

        // Act
        var result = await handler.Handle(query, CancellationToken.None);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.ShouldNotBeNull();
        result.Value!.LastBotMessage.ShouldBe("That's wonderful to hear!");
    }
}
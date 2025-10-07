using Application.Assessments.Start;

namespace Application.UnitTests.Assessments.Commands;

public class StartAssessmentCommandHandlerTests : TestBase
{
    [Fact]
    public async Task Handle_ValidCommand_Should_Return_Success()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var user = CreateUser(userId);
        var weekStartDate = DateTime.UtcNow.Date.AddDays(-(int)DateTime.UtcNow.DayOfWeek + 1); // Monday

        var context = CreateDbContext();
        var userContext = CreateUserContext(userId);
        var chatbotService = Substitute.For<IChatbotService>();

        // Setup user exists
        context.Users.AsNoTracking()
            .Returns(new[] { user }.AsQueryable());

        // Setup no existing assessment
        context.WeeklyAssessments.AsNoTracking()
            .Returns(new WeeklyAssessment[0].AsQueryable());

        // Setup chatbot service responses
        chatbotService.GetGreetingMessageAsync(Arg.Any<CancellationToken>())
            .Returns("Welcome to your weekly assessment!");
        chatbotService.GetNextQuestionAsync("achievements", Arg.Any<List<ConversationMessage>>(), Arg.Any<CancellationToken>())
            .Returns("What was your biggest win this week?");

        var handler = new StartAssessmentCommandHandler(context, userContext, chatbotService);
        var command = new StartAssessmentCommand
        {
            UserId = userId,
            WeekStartDate = weekStartDate
        };

        // Act
        var result = await handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.AssessmentId.ShouldNotBe(Guid.Empty);
        result.Value.GreetingMessage.ShouldBe("Welcome to your weekly assessment!");
        result.Value.FirstQuestion.ShouldBe("What was your biggest win this week?");
        result.Value.WeekStartDate.ShouldBe(weekStartDate);
        result.Value.WeekEndDate.ShouldBe(weekStartDate.AddDays(6));
        result.Value.SuggestedResponses.ShouldNotBeEmpty();

        context.WeeklyAssessments.Received(1).Add(Arg.Any<WeeklyAssessment>());
        await context.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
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

        var handler = new StartAssessmentCommandHandler(context, userContext, chatbotService);
        var command = new StartAssessmentCommand
        {
            UserId = userId,
            WeekStartDate = DateTime.UtcNow.Date
        };

        // Act
        var result = await handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.Code.ShouldBe("Users.Unauthorized");
        context.WeeklyAssessments.DidNotReceive().Add(Arg.Any<WeeklyAssessment>());
        await context.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_UserNotFound_Should_Return_Failure()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var context = CreateDbContext();
        var userContext = CreateUserContext(userId);
        var chatbotService = Substitute.For<IChatbotService>();

        // Setup user does not exist
        context.Users.AsNoTracking()
            .Returns(new User[0].AsQueryable());

        var handler = new StartAssessmentCommandHandler(context, userContext, chatbotService);
        var command = new StartAssessmentCommand
        {
            UserId = userId,
            WeekStartDate = DateTime.UtcNow.Date
        };

        // Act
        var result = await handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.Code.ShouldBe("Users.NotFound");
        context.WeeklyAssessments.DidNotReceive().Add(Arg.Any<WeeklyAssessment>());
        await context.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_ExistingAssessment_Should_Return_Failure()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var user = CreateUser(userId);
        var weekStartDate = DateTime.UtcNow.Date;

        var existingAssessment = WeeklyAssessment.Create(userId, weekStartDate);

        var context = CreateDbContext();
        var userContext = CreateUserContext(userId);
        var chatbotService = Substitute.For<IChatbotService>();

        // Setup user exists
        context.Users.AsNoTracking()
            .Returns(new[] { user }.AsQueryable());

        // Setup existing assessment
        context.WeeklyAssessments.AsNoTracking()
            .Returns(new[] { existingAssessment }.AsQueryable());

        var handler = new StartAssessmentCommandHandler(context, userContext, chatbotService);
        var command = new StartAssessmentCommand
        {
            UserId = userId,
            WeekStartDate = weekStartDate
        };

        // Act
        var result = await handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.Code.ShouldBe("Assessments.AlreadyExists");
        context.WeeklyAssessments.DidNotReceive().Add(Arg.Any<WeeklyAssessment>());
        await context.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_ValidCommand_Should_Call_ChatbotService()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var user = CreateUser(userId);
        var weekStartDate = DateTime.UtcNow.Date;

        var context = CreateDbContext();
        var userContext = CreateUserContext(userId);
        var chatbotService = Substitute.For<IChatbotService>();

        // Setup user exists and no existing assessment
        context.Users.AsNoTracking().Returns(new[] { user }.AsQueryable());
        context.WeeklyAssessments.AsNoTracking().Returns(new WeeklyAssessment[0].AsQueryable());

        chatbotService.GetGreetingMessageAsync(Arg.Any<CancellationToken>())
            .Returns("Test greeting");
        chatbotService.GetNextQuestionAsync(Arg.Any<string>(), Arg.Any<List<ConversationMessage>>(), Arg.Any<CancellationToken>())
            .Returns("Test question");

        var handler = new StartAssessmentCommandHandler(context, userContext, chatbotService);
        var command = new StartAssessmentCommand
        {
            UserId = userId,
            WeekStartDate = weekStartDate
        };

        // Act
        await handler.Handle(command, CancellationToken.None);

        // Assert
        await chatbotService.Received(1).GetGreetingMessageAsync(Arg.Any<CancellationToken>());
        await chatbotService.Received(1).GetNextQuestionAsync("achievements", Arg.Any<List<ConversationMessage>>(), Arg.Any<CancellationToken>());
    }
}
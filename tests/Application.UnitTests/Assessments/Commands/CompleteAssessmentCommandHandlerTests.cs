using Application.Assessments.Complete;

namespace Application.UnitTests.Assessments.Commands;

public class CompleteAssessmentCommandHandlerTests : TestBase
{
    [Fact]
    public async Task Handle_ValidCommand_Should_Return_Success()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var assessmentId = Guid.NewGuid();
        var assessment = WeeklyAssessment.Create(userId, DateTime.UtcNow.Date);
        assessment.StartAssessment();
        assessment.AddMessage(MessageType.UserResponse, "I had a great week!");

        var context = CreateDbContext();
        var userContext = CreateUserContext(userId);
        var aiAnalysisService = Substitute.For<IAIAnalysisService>();
        var chatbotService = Substitute.For<IChatbotService>();

        // Setup assessment exists
        context.WeeklyAssessments
            .Include(Arg.Any<string>())
            .Returns(new[] { assessment }.AsQueryable());

        // Setup chatbot service
        chatbotService.IsAssessmentCompleteAsync(Arg.Any<List<ConversationMessage>>(), Arg.Any<CancellationToken>())
            .Returns(true);

        // Setup AI analysis
        var analysisResult = AssessmentAnalysis.Create(
            Guid.Empty, 7.5, 0.8,
            new List<string> { "exercise", "work" },
            new List<IdentifiedChallenge>(),
            new List<string> { "completed project" },
            new SentimentAnalysis(0.7, 0.2, 0.1));

        aiAnalysisService.AnalyzeResponsesAsync(Arg.Any<List<ConversationMessage>>(), Arg.Any<CancellationToken>())
            .Returns(analysisResult);

        // Setup advice generation
        var advice = new List<GeneratedAdvice>
        {
            GeneratedAdvice.Create(assessmentId, AdviceType.ActionableTask, AdviceCategory.Health,
                "Exercise More", "Try to exercise daily", "Go for a 30-minute walk", DateTime.UtcNow.AddDays(1))
        };

        aiAnalysisService.GenerateAdviceAsync(Arg.Any<AssessmentAnalysis>(), assessmentId, Arg.Any<CancellationToken>())
            .Returns(advice);

        // Setup completion message
        chatbotService.GetCompletionMessageAsync(Arg.Any<AssessmentAnalysis>(), Arg.Any<CancellationToken>())
            .Returns("Great job completing your assessment!");

        var handler = new CompleteAssessmentCommandHandler(context, userContext, aiAnalysisService, chatbotService);
        var command = new CompleteAssessmentCommand
        {
            AssessmentId = assessmentId,
            UserId = userId
        };

        // Act
        var result = await handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.CompletionMessage.ShouldBe("Great job completing your assessment!");
        result.Value.MoodScore.ShouldBe(7.5);
        result.Value.ExtractedThemes.ShouldContain("exercise");
        result.Value.ExtractedThemes.ShouldContain("work");
        result.Value.GeneratedAdvice.ShouldContain("Exercise More");

        context.AssessmentAnalyses.Received(1).Add(Arg.Any<AssessmentAnalysis>());
        context.GeneratedAdvice.Received(1).AddRange(Arg.Any<IEnumerable<GeneratedAdvice>>());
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
        var aiAnalysisService = Substitute.For<IAIAnalysisService>();
        var chatbotService = Substitute.For<IChatbotService>();

        var handler = new CompleteAssessmentCommandHandler(context, userContext, aiAnalysisService, chatbotService);
        var command = new CompleteAssessmentCommand
        {
            AssessmentId = assessmentId,
            UserId = userId
        };

        // Act
        var result = await handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.Code.ShouldBe("Users.Unauthorized");
        await aiAnalysisService.DidNotReceive().AnalyzeResponsesAsync(Arg.Any<List<ConversationMessage>>(), Arg.Any<CancellationToken>());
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
        var aiAnalysisService = Substitute.For<IAIAnalysisService>();
        var chatbotService = Substitute.For<IChatbotService>();

        // Setup no assessment found
        context.WeeklyAssessments
            .Include(Arg.Any<string>())
            .Returns(new WeeklyAssessment[0].AsQueryable());

        var handler = new CompleteAssessmentCommandHandler(context, userContext, aiAnalysisService, chatbotService);
        var command = new CompleteAssessmentCommand
        {
            AssessmentId = assessmentId,
            UserId = userId
        };

        // Act
        var result = await handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.Code.ShouldBe("Assessments.NotFound");
        await aiAnalysisService.DidNotReceive().AnalyzeResponsesAsync(Arg.Any<List<ConversationMessage>>(), Arg.Any<CancellationToken>());
        await context.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_AssessmentNotInProgress_Should_Return_Failure()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var assessmentId = Guid.NewGuid();
        var assessment = WeeklyAssessment.Create(userId, DateTime.UtcNow.Date);
        // Don't start assessment - should be in Pending status

        var context = CreateDbContext();
        var userContext = CreateUserContext(userId);
        var aiAnalysisService = Substitute.For<IAIAnalysisService>();
        var chatbotService = Substitute.For<IChatbotService>();

        // Setup assessment exists but not in progress
        context.WeeklyAssessments
            .Include(Arg.Any<string>())
            .Returns(new[] { assessment }.AsQueryable());

        var handler = new CompleteAssessmentCommandHandler(context, userContext, aiAnalysisService, chatbotService);
        var command = new CompleteAssessmentCommand
        {
            AssessmentId = assessmentId,
            UserId = userId
        };

        // Act
        var result = await handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.Code.ShouldBe("Assessments.InvalidStatus");
        await aiAnalysisService.DidNotReceive().AnalyzeResponsesAsync(Arg.Any<List<ConversationMessage>>(), Arg.Any<CancellationToken>());
        await context.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_ConversationNotComplete_Should_Return_Failure()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var assessmentId = Guid.NewGuid();
        var assessment = WeeklyAssessment.Create(userId, DateTime.UtcNow.Date);
        assessment.StartAssessment();

        var context = CreateDbContext();
        var userContext = CreateUserContext(userId);
        var aiAnalysisService = Substitute.For<IAIAnalysisService>();
        var chatbotService = Substitute.For<IChatbotService>();

        // Setup assessment exists
        context.WeeklyAssessments
            .Include(Arg.Any<string>())
            .Returns(new[] { assessment }.AsQueryable());

        // Setup conversation not complete
        chatbotService.IsAssessmentCompleteAsync(Arg.Any<List<ConversationMessage>>(), Arg.Any<CancellationToken>())
            .Returns(false);

        var handler = new CompleteAssessmentCommandHandler(context, userContext, aiAnalysisService, chatbotService);
        var command = new CompleteAssessmentCommand
        {
            AssessmentId = assessmentId,
            UserId = userId
        };

        // Act
        var result = await handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.Code.ShouldBe("Assessments.ConversationNotComplete");
        await aiAnalysisService.DidNotReceive().AnalyzeResponsesAsync(Arg.Any<List<ConversationMessage>>(), Arg.Any<CancellationToken>());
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
        var aiAnalysisService = Substitute.For<IAIAnalysisService>();
        var chatbotService = Substitute.For<IChatbotService>();

        // Setup assessment exists but belongs to different user
        context.WeeklyAssessments
            .Include(Arg.Any<string>())
            .Returns(new[] { assessment }.AsQueryable());

        var handler = new CompleteAssessmentCommandHandler(context, userContext, aiAnalysisService, chatbotService);
        var command = new CompleteAssessmentCommand
        {
            AssessmentId = assessmentId,
            UserId = userId
        };

        // Act
        var result = await handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.Code.ShouldBe("Users.Unauthorized");
        await aiAnalysisService.DidNotReceive().AnalyzeResponsesAsync(Arg.Any<List<ConversationMessage>>(), Arg.Any<CancellationToken>());
        await context.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_ValidCommand_Should_Call_Services_In_Correct_Order()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var assessmentId = Guid.NewGuid();
        var assessment = WeeklyAssessment.Create(userId, DateTime.UtcNow.Date);
        assessment.StartAssessment();
        assessment.AddMessage(MessageType.UserResponse, "Test response");

        var context = CreateDbContext();
        var userContext = CreateUserContext(userId);
        var aiAnalysisService = Substitute.For<IAIAnalysisService>();
        var chatbotService = Substitute.For<IChatbotService>();

        context.WeeklyAssessments.Include(Arg.Any<string>()).Returns(new[] { assessment }.AsQueryable());
        chatbotService.IsAssessmentCompleteAsync(Arg.Any<List<ConversationMessage>>(), Arg.Any<CancellationToken>()).Returns(true);

        var analysisResult = AssessmentAnalysis.Create(Guid.Empty, 5.0, 0.5, new List<string>(), new List<IdentifiedChallenge>(), new List<string>(), new SentimentAnalysis());
        aiAnalysisService.AnalyzeResponsesAsync(Arg.Any<List<ConversationMessage>>(), Arg.Any<CancellationToken>()).Returns(analysisResult);
        aiAnalysisService.GenerateAdviceAsync(Arg.Any<AssessmentAnalysis>(), assessmentId, Arg.Any<CancellationToken>()).Returns(new List<GeneratedAdvice>());
        chatbotService.GetCompletionMessageAsync(Arg.Any<AssessmentAnalysis>(), Arg.Any<CancellationToken>()).Returns("Complete!");

        var handler = new CompleteAssessmentCommandHandler(context, userContext, aiAnalysisService, chatbotService);
        var command = new CompleteAssessmentCommand { AssessmentId = assessmentId, UserId = userId };

        // Act
        await handler.Handle(command, CancellationToken.None);

        // Assert
        Received.InOrder(async () =>
        {
            await chatbotService.IsAssessmentCompleteAsync(Arg.Any<List<ConversationMessage>>(), Arg.Any<CancellationToken>());
            await aiAnalysisService.AnalyzeResponsesAsync(Arg.Any<List<ConversationMessage>>(), Arg.Any<CancellationToken>());
            await aiAnalysisService.GenerateAdviceAsync(Arg.Any<AssessmentAnalysis>(), assessmentId, Arg.Any<CancellationToken>());
            await chatbotService.GetCompletionMessageAsync(Arg.Any<AssessmentAnalysis>(), Arg.Any<CancellationToken>());
        });
    }
}
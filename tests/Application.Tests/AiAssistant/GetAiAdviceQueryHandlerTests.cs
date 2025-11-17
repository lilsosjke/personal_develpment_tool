using Application.Abstractions.Authentication;
using Application.Abstractions.Messaging;
using Application.Abstractions.Services;
using Application.AiAssistant.GetAiAdvice;
using Domain.Users;
using SharedKernel;

namespace Application.Tests.AiAssistant;

public sealed class GetAiAdviceQueryHandlerTests
{
    private readonly IAiAssistantService _aiAssistantService;
    private readonly IUserContext _userContext;
    private readonly IDateTimeProvider _dateTimeProvider;
    private readonly GetAiAdviceQueryHandler _handler;
    private readonly Guid _userId = Guid.NewGuid();
    private readonly DateTime _now = new(2024, 1, 15, 10, 0, 0, DateTimeKind.Utc);

    public GetAiAdviceQueryHandlerTests()
    {
        _aiAssistantService = Substitute.For<IAiAssistantService>();
        _userContext = Substitute.For<IUserContext>();
        _dateTimeProvider = Substitute.For<IDateTimeProvider>();

        _userContext.UserId.Returns(_userId);
        _dateTimeProvider.UtcNow.Returns(_now);

        _handler = new GetAiAdviceQueryHandler(_aiAssistantService, _userContext, _dateTimeProvider);
    }

    [Fact]
    public async Task Handle_Should_ReturnAdvice_WhenServiceReturnsSuccess()
    {
        // Arrange
        var advice = "Great job on maintaining consistency! Keep up the good work.";
        _aiAssistantService.GetPersonalizedAdviceAsync(_userId, Arg.Any<CancellationToken>())
            .Returns(Result.Success(advice));

        var query = new GetAiAdviceQuery { UserId = _userId };

        // Act
        var result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.Advice.ShouldBe(advice);
        result.Value.GeneratedAt.ShouldBe(_now);
        result.Value.KeyInsights.ShouldNotBeEmpty();
    }

    [Fact]
    public async Task Handle_Should_ReturnFailure_WhenUserIsUnauthorized()
    {
        // Arrange
        var differentUserId = Guid.NewGuid();
        _userContext.UserId.Returns(differentUserId);

        var query = new GetAiAdviceQuery { UserId = _userId };

        // Act
        var result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.ShouldBe(UserErrors.Unauthorized());
    }

    [Fact]
    public async Task Handle_Should_ReturnFailure_WhenServiceFails()
    {
        // Arrange
        var error = Error.Failure("AiService.Error", "AI service is unavailable");
        _aiAssistantService.GetPersonalizedAdviceAsync(_userId, Arg.Any<CancellationToken>())
            .Returns(Result.Failure<string>(error));

        var query = new GetAiAdviceQuery { UserId = _userId };

        // Act
        var result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.ShouldBe(error);
    }

    [Fact]
    public async Task Handle_Should_ExtractKeyInsights_FromAdvice()
    {
        // Arrange
        var advice = "Line 1: Important insight\nLine 2: Another key point\nLine 3: Third insight";
        _aiAssistantService.GetPersonalizedAdviceAsync(_userId, Arg.Any<CancellationToken>())
            .Returns(Result.Success(advice));

        var query = new GetAiAdviceQuery { UserId = _userId };

        // Act
        var result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.KeyInsights.Count.ShouldBe(3);
    }
}

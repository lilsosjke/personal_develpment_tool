using Application.Abstractions.Authentication;
using Application.Abstractions.Data;
using Application.Goals;
using Application.Progress.LogProgress;
using Domain.Goals;
using Domain.Users;
using Microsoft.EntityFrameworkCore;
using SharedKernel;

namespace Application.Tests.Progress;

public sealed class LogProgressCommandHandlerTests
{
    private readonly IApplicationDbContext _context;
    private readonly IDateTimeProvider _dateTimeProvider;
    private readonly IUserContext _userContext;
    private readonly LogProgressCommandHandler _handler;
    private readonly Guid _userId = Guid.NewGuid();
    private readonly Guid _goalId = Guid.NewGuid();
    private readonly DateTime _now = new(2024, 1, 15, 10, 0, 0, DateTimeKind.Utc);

    public LogProgressCommandHandlerTests()
    {
        _context = Substitute.For<IApplicationDbContext>();
        _dateTimeProvider = Substitute.For<IDateTimeProvider>();
        _userContext = Substitute.For<IUserContext>();

        _dateTimeProvider.UtcNow.Returns(_now);
        _userContext.UserId.Returns(_userId);

        _handler = new LogProgressCommandHandler(_context, _dateTimeProvider, _userContext);
    }

    [Fact]
    public async Task Handle_Should_ReturnSuccess_WhenLoggingBooleanProgress()
    {
        // Arrange
        var goal = Goal.Create(_userId, "Test Goal", "Test Description",
            GoalCategory.Health, GoalFrequency.Daily, DateTime.Today, _now.AddDays(-1)).Value;
        typeof(Goal).GetProperty("Id")!.SetValue(goal, _goalId);

        var goals = new List<Goal> { goal }.AsQueryable().BuildMockDbSet();
        _context.Goals.Returns(goals);

        var progressLogs = new List<ProgressLog>().AsQueryable().BuildMockDbSet();
        _context.ProgressLogs.Returns(progressLogs);

        var command = new LogProgressCommand
        {
            GoalId = _goalId,
            UserId = _userId,
            LogDate = DateTime.Today,
            IsCompleted = true,
            Notes = "Completed today"
        };

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.ShouldNotBe(Guid.Empty);
        _context.ProgressLogs.Received(1).Add(Arg.Any<ProgressLog>());
        await _context.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_Should_ReturnSuccess_WhenLoggingPercentageProgress()
    {
        // Arrange
        var goal = Goal.Create(_userId, "Test Goal", "Test Description",
            GoalCategory.Learning, GoalFrequency.Weekly, DateTime.Today, _now.AddDays(-1)).Value;
        typeof(Goal).GetProperty("Id")!.SetValue(goal, _goalId);

        var goals = new List<Goal> { goal }.AsQueryable().BuildMockDbSet();
        _context.Goals.Returns(goals);

        var progressLogs = new List<ProgressLog>().AsQueryable().BuildMockDbSet();
        _context.ProgressLogs.Returns(progressLogs);

        var command = new LogProgressCommand
        {
            GoalId = _goalId,
            UserId = _userId,
            LogDate = DateTime.Today,
            PercentageCompleted = 75,
            Notes = "Made good progress"
        };

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.ShouldNotBe(Guid.Empty);
        _context.ProgressLogs.Received(1).Add(Arg.Any<ProgressLog>());
        await _context.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_Should_ReturnFailure_WhenUserIsUnauthorized()
    {
        // Arrange
        var differentUserId = Guid.NewGuid();
        _userContext.UserId.Returns(differentUserId);

        var command = new LogProgressCommand
        {
            GoalId = _goalId,
            UserId = _userId,
            LogDate = DateTime.Today,
            IsCompleted = true
        };

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.ShouldBe(UserErrors.Unauthorized());
    }

    [Fact]
    public async Task Handle_Should_ReturnFailure_WhenGoalNotFound()
    {
        // Arrange
        var goals = new List<Goal>().AsQueryable().BuildMockDbSet();
        _context.Goals.Returns(goals);

        var command = new LogProgressCommand
        {
            GoalId = _goalId,
            UserId = _userId,
            LogDate = DateTime.Today,
            IsCompleted = true
        };

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.ShouldBe(GoalErrors.NotFound(_goalId));
    }

    [Fact]
    public async Task Handle_Should_ReturnFailure_WhenGoalBelongsToDifferentUser()
    {
        // Arrange
        var differentUserId = Guid.NewGuid();
        var goal = Goal.Create(differentUserId, "Test Goal", "Test Description",
            GoalCategory.Health, GoalFrequency.Daily, DateTime.Today, _now.AddDays(-1)).Value;
        typeof(Goal).GetProperty("Id")!.SetValue(goal, _goalId);

        var goals = new List<Goal> { goal }.AsQueryable().BuildMockDbSet();
        _context.Goals.Returns(goals);

        var command = new LogProgressCommand
        {
            GoalId = _goalId,
            UserId = _userId,
            LogDate = DateTime.Today,
            IsCompleted = true
        };

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.ShouldBe(GoalErrors.Unauthorized);
    }

    [Fact]
    public async Task Handle_Should_ReturnFailure_WhenNeitherBooleanNorPercentageProvided()
    {
        // Arrange
        var goal = Goal.Create(_userId, "Test Goal", "Test Description",
            GoalCategory.Health, GoalFrequency.Daily, DateTime.Today, _now.AddDays(-1)).Value;
        typeof(Goal).GetProperty("Id")!.SetValue(goal, _goalId);

        var goals = new List<Goal> { goal }.AsQueryable().BuildMockDbSet();
        _context.Goals.Returns(goals);

        var command = new LogProgressCommand
        {
            GoalId = _goalId,
            UserId = _userId,
            LogDate = DateTime.Today,
            Notes = "No progress value"
        };

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.Code.ShouldBe("ProgressLog.MissingValue");
    }

    [Fact]
    public async Task Handle_Should_ReturnFailure_WhenPercentageIsInvalid()
    {
        // Arrange
        var goal = Goal.Create(_userId, "Test Goal", "Test Description",
            GoalCategory.Health, GoalFrequency.Daily, DateTime.Today, _now.AddDays(-1)).Value;
        typeof(Goal).GetProperty("Id")!.SetValue(goal, _goalId);

        var goals = new List<Goal> { goal }.AsQueryable().BuildMockDbSet();
        _context.Goals.Returns(goals);

        var command = new LogProgressCommand
        {
            GoalId = _goalId,
            UserId = _userId,
            LogDate = DateTime.Today,
            PercentageCompleted = 150
        };

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.Code.ShouldBe("ProgressValue.InvalidPercentage");
    }
}

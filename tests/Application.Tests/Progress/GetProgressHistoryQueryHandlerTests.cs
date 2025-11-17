using Application.Abstractions.Authentication;
using Application.Abstractions.Data;
using Application.Goals;
using Application.Progress.GetProgressHistory;
using Domain.Goals;
using Microsoft.EntityFrameworkCore;
using SharedKernel;

namespace Application.Tests.Progress;

public sealed class GetProgressHistoryQueryHandlerTests
{
    private readonly IApplicationDbContext _context;
    private readonly IUserContext _userContext;
    private readonly GetProgressHistoryQueryHandler _handler;
    private readonly Guid _userId = Guid.NewGuid();
    private readonly Guid _goalId = Guid.NewGuid();
    private readonly DateTime _now = new(2024, 1, 15, 10, 0, 0, DateTimeKind.Utc);

    public GetProgressHistoryQueryHandlerTests()
    {
        _context = Substitute.For<IApplicationDbContext>();
        _userContext = Substitute.For<IUserContext>();

        _userContext.UserId.Returns(_userId);

        _handler = new GetProgressHistoryQueryHandler(_context, _userContext);
    }

    [Fact]
    public async Task Handle_Should_ReturnProgressLogs_WhenGoalExists()
    {
        // Arrange
        var goal = Goal.Create(_userId, "Test Goal", "Description",
            GoalCategory.Health, GoalFrequency.Daily, DateTime.Today, _now).Value;
        typeof(Goal).GetProperty("Id")!.SetValue(goal, _goalId);

        var goals = new List<Goal> { goal }.AsQueryable().BuildMockDbSet();
        _context.Goals.Returns(goals);

        var progressValue1 = ProgressValue.CreateBoolean(true).Value;
        var progressLog1 = ProgressLog.Create(_goalId, _userId, DateTime.Today, progressValue1, "Note 1", _now).Value;

        var progressValue2 = ProgressValue.CreatePercentage(75).Value;
        var progressLog2 = ProgressLog.Create(_goalId, _userId, DateTime.Today.AddDays(-1), progressValue2, "Note 2", _now).Value;

        var progressLogs = new List<ProgressLog> { progressLog1, progressLog2 }.AsQueryable().BuildMockDbSet();
        _context.ProgressLogs.Returns(progressLogs);

        var query = new GetProgressHistoryQuery { GoalId = _goalId };

        // Act
        var result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.Count.ShouldBe(2);
    }

    [Fact]
    public async Task Handle_Should_FilterByStartDate_WhenStartDateProvided()
    {
        // Arrange
        var goal = Goal.Create(_userId, "Test Goal", "Description",
            GoalCategory.Health, GoalFrequency.Daily, DateTime.Today, _now).Value;
        typeof(Goal).GetProperty("Id")!.SetValue(goal, _goalId);

        var goals = new List<Goal> { goal }.AsQueryable().BuildMockDbSet();
        _context.Goals.Returns(goals);

        var progressValue1 = ProgressValue.CreateBoolean(true).Value;
        var progressLog1 = ProgressLog.Create(_goalId, _userId, DateTime.Today, progressValue1, null, _now).Value;

        var progressValue2 = ProgressValue.CreateBoolean(true).Value;
        var progressLog2 = ProgressLog.Create(_goalId, _userId, DateTime.Today.AddDays(-5), progressValue2, null, _now).Value;

        var progressLogs = new List<ProgressLog> { progressLog1, progressLog2 }.AsQueryable().BuildMockDbSet();
        _context.ProgressLogs.Returns(progressLogs);

        var query = new GetProgressHistoryQuery
        {
            GoalId = _goalId,
            StartDate = DateTime.Today.AddDays(-2)
        };

        // Act
        var result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.Count.ShouldBe(1);
        result.Value[0].LogDate.ShouldBe(DateTime.Today);
    }

    [Fact]
    public async Task Handle_Should_ReturnFailure_WhenGoalNotFound()
    {
        // Arrange
        var goals = new List<Goal>().AsQueryable().BuildMockDbSet();
        _context.Goals.Returns(goals);

        var query = new GetProgressHistoryQuery { GoalId = _goalId };

        // Act
        var result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.ShouldBe(GoalErrors.NotFound(_goalId));
    }

    [Fact]
    public async Task Handle_Should_ReturnFailure_WhenGoalBelongsToDifferentUser()
    {
        // Arrange
        var differentUserId = Guid.NewGuid();
        var goal = Goal.Create(differentUserId, "Test Goal", "Description",
            GoalCategory.Health, GoalFrequency.Daily, DateTime.Today, _now).Value;
        typeof(Goal).GetProperty("Id")!.SetValue(goal, _goalId);

        var goals = new List<Goal> { goal }.AsQueryable().BuildMockDbSet();
        _context.Goals.Returns(goals);

        var query = new GetProgressHistoryQuery { GoalId = _goalId };

        // Act
        var result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.ShouldBe(GoalErrors.Unauthorized);
    }
}

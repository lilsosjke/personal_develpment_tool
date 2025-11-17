using Application.Abstractions.Authentication;
using Application.Abstractions.Data;
using Application.Goals;
using Application.Goals.Update;
using Application.Tests.TestHelpers;
using Domain.Goals;
using Domain.Users;
using Microsoft.EntityFrameworkCore;
using SharedKernel;

namespace Application.Tests.Goals;

public sealed class UpdateGoalCommandHandlerTests
{
    private readonly IApplicationDbContext _context;
    private readonly IDateTimeProvider _dateTimeProvider;
    private readonly IUserContext _userContext;
    private readonly UpdateGoalCommandHandler _handler;
    private readonly Guid _userId = Guid.NewGuid();
    private readonly Guid _goalId = Guid.NewGuid();
    private readonly DateTime _now = new(2024, 1, 15, 10, 0, 0, DateTimeKind.Utc);

    public UpdateGoalCommandHandlerTests()
    {
        _context = Substitute.For<IApplicationDbContext>();
        _dateTimeProvider = Substitute.For<IDateTimeProvider>();
        _userContext = Substitute.For<IUserContext>();

        _dateTimeProvider.UtcNow.Returns(_now);
        _userContext.UserId.Returns(_userId);

        _handler = new UpdateGoalCommandHandler(_context, _dateTimeProvider, _userContext);
    }

    [Fact]
    public async Task Handle_Should_ReturnSuccess_WhenCommandIsValid()
    {
        // Arrange
        var goal = Goal.Create(_userId, "Original Title", "Original Description",
            GoalCategory.Health, GoalFrequency.Daily, DateTime.Today, _now.AddDays(-1)).Value;
        typeof(Goal).GetProperty("Id")!.SetValue(goal, _goalId);

        var goals = new List<Goal> { goal }.AsQueryable().BuildMockDbSet();
        _context.Goals.Returns(goals);

        var command = new UpdateGoalCommand
        {
            GoalId = _goalId,
            UserId = _userId,
            Title = "Updated Title",
            Description = "Updated Description",
            Category = GoalCategory.Fitness,
            Frequency = GoalFrequency.Weekly
        };

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        goal.Title.ShouldBe("Updated Title");
        goal.Description.ShouldBe("Updated Description");
        goal.Category.ShouldBe(GoalCategory.Fitness);
        goal.Frequency.ShouldBe(GoalFrequency.Weekly);
        await _context.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_Should_ReturnFailure_WhenUserIsUnauthorized()
    {
        // Arrange
        var differentUserId = Guid.NewGuid();
        _userContext.UserId.Returns(differentUserId);

        var command = new UpdateGoalCommand
        {
            GoalId = _goalId,
            UserId = _userId,
            Title = "Updated Title",
            Description = "Updated Description",
            Category = GoalCategory.Fitness,
            Frequency = GoalFrequency.Weekly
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

        var command = new UpdateGoalCommand
        {
            GoalId = _goalId,
            UserId = _userId,
            Title = "Updated Title",
            Description = "Updated Description",
            Category = GoalCategory.Fitness,
            Frequency = GoalFrequency.Weekly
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
        var goal = Goal.Create(differentUserId, "Original Title", "Original Description",
            GoalCategory.Health, GoalFrequency.Daily, DateTime.Today, _now.AddDays(-1)).Value;
        typeof(Goal).GetProperty("Id")!.SetValue(goal, _goalId);

        var goals = new List<Goal> { goal }.AsQueryable().BuildMockDbSet();
        _context.Goals.Returns(goals);

        var command = new UpdateGoalCommand
        {
            GoalId = _goalId,
            UserId = _userId,
            Title = "Updated Title",
            Description = "Updated Description",
            Category = GoalCategory.Fitness,
            Frequency = GoalFrequency.Weekly
        };

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.ShouldBe(GoalErrors.Unauthorized);
    }

    [Fact]
    public async Task Handle_Should_ReturnFailure_WhenTitleIsEmpty()
    {
        // Arrange
        var goal = Goal.Create(_userId, "Original Title", "Original Description",
            GoalCategory.Health, GoalFrequency.Daily, DateTime.Today, _now.AddDays(-1)).Value;
        typeof(Goal).GetProperty("Id")!.SetValue(goal, _goalId);

        var goals = new List<Goal> { goal }.AsQueryable().BuildMockDbSet();
        _context.Goals.Returns(goals);

        var command = new UpdateGoalCommand
        {
            GoalId = _goalId,
            UserId = _userId,
            Title = "",
            Description = "Updated Description",
            Category = GoalCategory.Fitness,
            Frequency = GoalFrequency.Weekly
        };

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.Code.ShouldBe("Goal.InvalidTitle");
    }
}

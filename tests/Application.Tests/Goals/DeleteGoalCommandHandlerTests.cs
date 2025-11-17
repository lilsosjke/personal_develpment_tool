using Application.Abstractions.Authentication;
using Application.Abstractions.Data;
using Application.Goals;
using Application.Goals.Delete;
using Application.Tests.TestHelpers;
using Domain.Goals;
using Domain.Users;
using Microsoft.EntityFrameworkCore;
using SharedKernel;

namespace Application.Tests.Goals;

public sealed class DeleteGoalCommandHandlerTests
{
    private readonly IApplicationDbContext _context;
    private readonly IUserContext _userContext;
    private readonly DeleteGoalCommandHandler _handler;
    private readonly Guid _userId = Guid.NewGuid();
    private readonly Guid _goalId = Guid.NewGuid();
    private readonly DateTime _now = new(2024, 1, 15, 10, 0, 0, DateTimeKind.Utc);

    public DeleteGoalCommandHandlerTests()
    {
        _context = Substitute.For<IApplicationDbContext>();
        _userContext = Substitute.For<IUserContext>();

        _userContext.UserId.Returns(_userId);

        _handler = new DeleteGoalCommandHandler(_context, _userContext);
    }

    [Fact]
    public async Task Handle_Should_ReturnSuccess_WhenCommandIsValid()
    {
        // Arrange
        var goal = Goal.Create(_userId, "Test Goal", "Test Description",
            GoalCategory.Health, GoalFrequency.Daily, DateTime.Today, _now).Value;
        typeof(Goal).GetProperty("Id")!.SetValue(goal, _goalId);

        var goals = new List<Goal> { goal }.AsQueryable().BuildMockDbSet();
        _context.Goals.Returns(goals);

        var command = new DeleteGoalCommand
        {
            GoalId = _goalId,
            UserId = _userId
        };

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        _context.Goals.Received(1).Remove(goal);
        await _context.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_Should_ReturnFailure_WhenUserIsUnauthorized()
    {
        // Arrange
        var differentUserId = Guid.NewGuid();
        _userContext.UserId.Returns(differentUserId);

        var command = new DeleteGoalCommand
        {
            GoalId = _goalId,
            UserId = _userId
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

        var command = new DeleteGoalCommand
        {
            GoalId = _goalId,
            UserId = _userId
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
            GoalCategory.Health, GoalFrequency.Daily, DateTime.Today, _now).Value;
        typeof(Goal).GetProperty("Id")!.SetValue(goal, _goalId);

        var goals = new List<Goal> { goal }.AsQueryable().BuildMockDbSet();
        _context.Goals.Returns(goals);

        var command = new DeleteGoalCommand
        {
            GoalId = _goalId,
            UserId = _userId
        };

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.ShouldBe(GoalErrors.Unauthorized);
    }
}

using Application.Abstractions.Authentication;
using Application.Abstractions.Data;
using Application.Goals.GetUserGoals;
using Domain.Goals;
using Domain.Users;
using Microsoft.EntityFrameworkCore;
using SharedKernel;

namespace Application.Tests.Goals;

public sealed class GetUserGoalsQueryHandlerTests
{
    private readonly IApplicationDbContext _context;
    private readonly IUserContext _userContext;
    private readonly GetUserGoalsQueryHandler _handler;
    private readonly Guid _userId = Guid.NewGuid();
    private readonly DateTime _now = new(2024, 1, 15, 10, 0, 0, DateTimeKind.Utc);

    public GetUserGoalsQueryHandlerTests()
    {
        _context = Substitute.For<IApplicationDbContext>();
        _userContext = Substitute.For<IUserContext>();

        _userContext.UserId.Returns(_userId);

        _handler = new GetUserGoalsQueryHandler(_context, _userContext);
    }

    [Fact]
    public async Task Handle_Should_ReturnAllGoals_WhenNoFilterApplied()
    {
        // Arrange
        var goal1 = Goal.Create(_userId, "Goal 1", "Description 1",
            GoalCategory.Health, GoalFrequency.Daily, DateTime.Today, _now).Value;
        var goal2 = Goal.Create(_userId, "Goal 2", "Description 2",
            GoalCategory.Fitness, GoalFrequency.Weekly, DateTime.Today, _now).Value;

        var goals = new List<Goal> { goal1, goal2 }.AsQueryable().BuildMockDbSet();
        _context.Goals.Returns(goals);

        var query = new GetUserGoalsQuery { UserId = _userId };

        // Act
        var result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.Count.ShouldBe(2);
    }

    [Fact]
    public async Task Handle_Should_ReturnOnlyActiveGoals_WhenIsActiveIsTrue()
    {
        // Arrange
        var activeGoal = Goal.Create(_userId, "Active Goal", "Description",
            GoalCategory.Health, GoalFrequency.Daily, DateTime.Today, _now).Value;

        var inactiveGoal = Goal.Create(_userId, "Inactive Goal", "Description",
            GoalCategory.Fitness, GoalFrequency.Weekly, DateTime.Today, _now).Value;
        inactiveGoal.Deactivate(_now.AddDays(1));

        var goals = new List<Goal> { activeGoal, inactiveGoal }.AsQueryable().BuildMockDbSet();
        _context.Goals.Returns(goals);

        var query = new GetUserGoalsQuery { UserId = _userId, IsActive = true };

        // Act
        var result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.Count.ShouldBe(1);
        result.Value[0].Title.ShouldBe("Active Goal");
    }

    [Fact]
    public async Task Handle_Should_ReturnFailure_WhenUserIsUnauthorized()
    {
        // Arrange
        var differentUserId = Guid.NewGuid();
        _userContext.UserId.Returns(differentUserId);

        var query = new GetUserGoalsQuery { UserId = _userId };

        // Act
        var result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.ShouldBe(UserErrors.Unauthorized());
    }

    [Fact]
    public async Task Handle_Should_ReturnEmptyList_WhenUserHasNoGoals()
    {
        // Arrange
        var goals = new List<Goal>().AsQueryable().BuildMockDbSet();
        _context.Goals.Returns(goals);

        var query = new GetUserGoalsQuery { UserId = _userId };

        // Act
        var result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.ShouldBeEmpty();
    }
}

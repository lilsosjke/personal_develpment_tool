using Application.Abstractions.Authentication;
using Application.Abstractions.Data;
using Application.Goals.Create;
using Domain.Goals;
using Domain.Users;
using Microsoft.EntityFrameworkCore;
using SharedKernel;

namespace Application.Tests.Goals;

public sealed class CreateGoalCommandHandlerTests
{
    private readonly IApplicationDbContext _context;
    private readonly IDateTimeProvider _dateTimeProvider;
    private readonly IUserContext _userContext;
    private readonly CreateGoalCommandHandler _handler;
    private readonly Guid _userId = Guid.NewGuid();
    private readonly DateTime _now = new(2024, 1, 15, 10, 0, 0, DateTimeKind.Utc);

    public CreateGoalCommandHandlerTests()
    {
        _context = Substitute.For<IApplicationDbContext>();
        _dateTimeProvider = Substitute.For<IDateTimeProvider>();
        _userContext = Substitute.For<IUserContext>();

        _dateTimeProvider.UtcNow.Returns(_now);
        _userContext.UserId.Returns(_userId);

        _handler = new CreateGoalCommandHandler(_context, _dateTimeProvider, _userContext);
    }

    [Fact]
    public async Task Handle_Should_ReturnSuccess_WhenCommandIsValid()
    {
        // Arrange
        var user = User.Create("test@example.com", "John", "Doe", "hashedPassword", _now).Value;
        typeof(User).GetProperty("Id")!.SetValue(user, _userId);

        var users = new List<User> { user }.AsQueryable().BuildMockDbSet();
        _context.Users.Returns(users);

        var goals = new List<Goal>().AsQueryable().BuildMockDbSet();
        _context.Goals.Returns(goals);

        var command = new CreateGoalCommand
        {
            UserId = _userId,
            Title = "Exercise Daily",
            Description = "Exercise for 30 minutes",
            Category = GoalCategory.Fitness,
            Frequency = GoalFrequency.Daily,
            StartDate = DateTime.Today
        };

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.ShouldNotBe(Guid.Empty);
        _context.Goals.Received(1).Add(Arg.Any<Goal>());
        await _context.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_Should_ReturnFailure_WhenUserIsUnauthorized()
    {
        // Arrange
        var differentUserId = Guid.NewGuid();
        _userContext.UserId.Returns(differentUserId);

        var command = new CreateGoalCommand
        {
            UserId = _userId,
            Title = "Exercise Daily",
            Description = "Exercise for 30 minutes",
            Category = GoalCategory.Fitness,
            Frequency = GoalFrequency.Daily,
            StartDate = DateTime.Today
        };

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.ShouldBe(UserErrors.Unauthorized());
    }

    [Fact]
    public async Task Handle_Should_ReturnFailure_WhenUserNotFound()
    {
        // Arrange
        var users = new List<User>().AsQueryable().BuildMockDbSet();
        _context.Users.Returns(users);

        var command = new CreateGoalCommand
        {
            UserId = _userId,
            Title = "Exercise Daily",
            Description = "Exercise for 30 minutes",
            Category = GoalCategory.Fitness,
            Frequency = GoalFrequency.Daily,
            StartDate = DateTime.Today
        };

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.ShouldBe(UserErrors.NotFound(_userId));
    }

    [Fact]
    public async Task Handle_Should_ReturnFailure_WhenTitleIsEmpty()
    {
        // Arrange
        var user = User.Create("test@example.com", "John", "Doe", "hashedPassword", _now).Value;
        typeof(User).GetProperty("Id")!.SetValue(user, _userId);

        var users = new List<User> { user }.AsQueryable().BuildMockDbSet();
        _context.Users.Returns(users);

        var command = new CreateGoalCommand
        {
            UserId = _userId,
            Title = "",
            Description = "Exercise for 30 minutes",
            Category = GoalCategory.Fitness,
            Frequency = GoalFrequency.Daily,
            StartDate = DateTime.Today
        };

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.Code.ShouldBe("Goal.InvalidTitle");
    }
}

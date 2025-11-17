using Application.Abstractions.Authentication;
using Application.Abstractions.Data;
using Application.SelfChecks;
using Application.SelfChecks.Create;
using Domain.SelfChecks;
using Domain.Users;
using Microsoft.EntityFrameworkCore;
using SharedKernel;

namespace Application.Tests.SelfChecks;

public sealed class CreateSelfCheckCommandHandlerTests
{
    private readonly IApplicationDbContext _context;
    private readonly IDateTimeProvider _dateTimeProvider;
    private readonly IUserContext _userContext;
    private readonly CreateSelfCheckCommandHandler _handler;
    private readonly Guid _userId = Guid.NewGuid();
    private readonly DateTime _now = new(2024, 1, 15, 10, 0, 0, DateTimeKind.Utc);

    public CreateSelfCheckCommandHandlerTests()
    {
        _context = Substitute.For<IApplicationDbContext>();
        _dateTimeProvider = Substitute.For<IDateTimeProvider>();
        _userContext = Substitute.For<IUserContext>();

        _dateTimeProvider.UtcNow.Returns(_now);
        _userContext.UserId.Returns(_userId);

        _handler = new CreateSelfCheckCommandHandler(_context, _dateTimeProvider, _userContext);
    }

    [Fact]
    public async Task Handle_Should_ReturnSuccess_WhenCommandIsValid()
    {
        // Arrange
        var user = User.Create("test@example.com", "John", "Doe", "hashedPassword", _now).Value;
        typeof(User).GetProperty("Id")!.SetValue(user, _userId);

        var users = new List<User> { user }.AsQueryable().BuildMockDbSet();
        _context.Users.Returns(users);

        var selfChecks = new List<SelfCheck>().AsQueryable().BuildMockDbSet();
        _context.SelfChecks.Returns(selfChecks);

        var command = new CreateSelfCheckCommand
        {
            UserId = _userId,
            CheckDate = DateTime.Today,
            Mood = MoodLevel.Good,
            Motivation = MotivationLevel.High,
            Energy = EnergyLevel.High,
            Notes = "Feeling great today"
        };

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.ShouldNotBe(Guid.Empty);
        _context.SelfChecks.Received(1).Add(Arg.Any<SelfCheck>());
        await _context.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_Should_ReturnFailure_WhenUserIsUnauthorized()
    {
        // Arrange
        var differentUserId = Guid.NewGuid();
        _userContext.UserId.Returns(differentUserId);

        var command = new CreateSelfCheckCommand
        {
            UserId = _userId,
            CheckDate = DateTime.Today,
            Mood = MoodLevel.Good,
            Motivation = MotivationLevel.High,
            Energy = EnergyLevel.High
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

        var command = new CreateSelfCheckCommand
        {
            UserId = _userId,
            CheckDate = DateTime.Today,
            Mood = MoodLevel.Good,
            Motivation = MotivationLevel.High,
            Energy = EnergyLevel.High
        };

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.ShouldBe(UserErrors.NotFound(_userId));
    }

    [Fact]
    public async Task Handle_Should_ReturnFailure_WhenDuplicateEntryExists()
    {
        // Arrange
        var user = User.Create("test@example.com", "John", "Doe", "hashedPassword", _now).Value;
        typeof(User).GetProperty("Id")!.SetValue(user, _userId);

        var users = new List<User> { user }.AsQueryable().BuildMockDbSet();
        _context.Users.Returns(users);

        var existingSelfCheck = SelfCheck.Create(
            _userId,
            DateTime.Today,
            MoodLevel.Neutral,
            MotivationLevel.Neutral,
            EnergyLevel.Neutral,
            null,
            _now.AddHours(-2)).Value;

        var selfChecks = new List<SelfCheck> { existingSelfCheck }.AsQueryable().BuildMockDbSet();
        _context.SelfChecks.Returns(selfChecks);

        var command = new CreateSelfCheckCommand
        {
            UserId = _userId,
            CheckDate = DateTime.Today,
            Mood = MoodLevel.Good,
            Motivation = MotivationLevel.High,
            Energy = EnergyLevel.High
        };

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.ShouldBe(SelfCheckErrors.DuplicateEntry);
    }
}

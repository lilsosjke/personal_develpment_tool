using Application.Habits.Create;

namespace Application.UnitTests.Habits.Commands;

public class CreateHabitCommandHandlerTests : TestBase
{
    [Fact]
    public async Task Handle_ValidCommand_Should_Return_Success()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var user = CreateUser(userId);
        var context = CreateDbContext();
        var userContext = CreateUserContext(userId);

        // Setup user exists
        context.Users.AsNoTracking()
            .Returns(new[] { user }.AsQueryable());

        var handler = new CreateHabitCommandHandler(context, userContext);
        var command = new CreateHabitCommand
        {
            UserId = userId,
            Name = "Daily Exercise",
            Description = "30 minutes of exercise",
            Frequency = HabitFrequency.Daily,
            StartDate = DateTime.UtcNow.Date
        };

        // Act
        var result = await handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.ShouldNotBe(Guid.Empty);
        context.Habits.Received(1).Add(Arg.Any<Habit>());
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

        var handler = new CreateHabitCommandHandler(context, userContext);
        var command = new CreateHabitCommand
        {
            UserId = userId,
            Name = "Daily Exercise",
            Description = "30 minutes of exercise",
            Frequency = HabitFrequency.Daily
        };

        // Act
        var result = await handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.Code.ShouldBe("Users.Unauthorized");
        context.Habits.DidNotReceive().Add(Arg.Any<Habit>());
        await context.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_UserNotFound_Should_Return_Failure()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var context = CreateDbContext();
        var userContext = CreateUserContext(userId);

        // Setup user does not exist
        context.Users.AsNoTracking()
            .Returns(new User[0].AsQueryable());

        var handler = new CreateHabitCommandHandler(context, userContext);
        var command = new CreateHabitCommand
        {
            UserId = userId,
            Name = "Daily Exercise",
            Description = "30 minutes of exercise",
            Frequency = HabitFrequency.Daily
        };

        // Act
        var result = await handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.Code.ShouldBe("Users.NotFound");
        context.Habits.DidNotReceive().Add(Arg.Any<Habit>());
        await context.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Theory]
    [InlineData(HabitFrequency.Daily)]
    [InlineData(HabitFrequency.Weekly)]
    [InlineData(HabitFrequency.Monthly)]
    public async Task Handle_ValidFrequency_Should_Create_Habit(HabitFrequency frequency)
    {
        // Arrange
        var userId = Guid.NewGuid();
        var user = CreateUser(userId);
        var context = CreateDbContext();
        var userContext = CreateUserContext(userId);

        // Setup user exists
        context.Users.AsNoTracking()
            .Returns(new[] { user }.AsQueryable());

        var handler = new CreateHabitCommandHandler(context, userContext);
        var command = new CreateHabitCommand
        {
            UserId = userId,
            Name = "Test Habit",
            Description = "Test Description",
            Frequency = frequency
        };

        // Act
        var result = await handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        context.Habits.Received(1).Add(Arg.Is<Habit>(h => h.Frequency == frequency));
    }
}
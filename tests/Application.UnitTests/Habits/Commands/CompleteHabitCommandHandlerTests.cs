using Application.Habits.Complete;

namespace Application.UnitTests.Habits.Commands;

public class CompleteHabitCommandHandlerTests : TestBase
{
    [Fact]
    public async Task Handle_ValidCommand_Should_Return_Success()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var habitId = Guid.NewGuid();
        var habit = Habit.Create(userId, "Daily Exercise", "30 minutes", HabitFrequency.Daily);
        habit.Id = habitId;

        var context = CreateDbContext();
        var userContext = CreateUserContext(userId);

        // Setup habit exists and no completion today
        context.Habits.Returns(new[] { habit }.AsQueryable());
        context.HabitEntries.Returns(new HabitEntry[0].AsQueryable());

        var handler = new CompleteHabitCommandHandler(context, userContext);
        var command = new CompleteHabitCommand
        {
            HabitId = habitId,
            UserId = userId,
            Notes = "Completed 30 minutes of running"
        };

        // Act
        var result = await handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.ShouldNotBe(Guid.Empty);
        context.HabitEntries.Received(1).Add(Arg.Any<HabitEntry>());
        await context.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_UnauthorizedUser_Should_Return_Failure()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var differentUserId = Guid.NewGuid();
        var habitId = Guid.NewGuid();
        var context = CreateDbContext();
        var userContext = CreateUserContext(differentUserId);

        var handler = new CompleteHabitCommandHandler(context, userContext);
        var command = new CompleteHabitCommand
        {
            HabitId = habitId,
            UserId = userId,
            Notes = "Test completion"
        };

        // Act
        var result = await handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.Code.ShouldBe("Users.Unauthorized");
        context.HabitEntries.DidNotReceive().Add(Arg.Any<HabitEntry>());
        await context.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_HabitNotFound_Should_Return_Failure()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var habitId = Guid.NewGuid();
        var context = CreateDbContext();
        var userContext = CreateUserContext(userId);

        // Setup habit does not exist
        context.Habits.Returns(new Habit[0].AsQueryable());

        var handler = new CompleteHabitCommandHandler(context, userContext);
        var command = new CompleteHabitCommand
        {
            HabitId = habitId,
            UserId = userId,
            Notes = "Test completion"
        };

        // Act
        var result = await handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.Code.ShouldBe("Habits.NotFound");
        context.HabitEntries.DidNotReceive().Add(Arg.Any<HabitEntry>());
        await context.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_AlreadyCompletedToday_Should_Return_Failure()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var habitId = Guid.NewGuid();
        var habit = Habit.Create(userId, "Daily Exercise", "30 minutes", HabitFrequency.Daily);
        habit.Id = habitId;

        var todayEntry = HabitEntry.Create(habitId, userId, "Already completed");
        todayEntry.CompletedAt = DateTime.UtcNow.Date;

        var context = CreateDbContext();
        var userContext = CreateUserContext(userId);

        // Setup habit exists and already completed today
        context.Habits.Returns(new[] { habit }.AsQueryable());
        context.HabitEntries.Returns(new[] { todayEntry }.AsQueryable());

        var handler = new CompleteHabitCommandHandler(context, userContext);
        var command = new CompleteHabitCommand
        {
            HabitId = habitId,
            UserId = userId,
            Notes = "Second completion attempt"
        };

        // Act
        var result = await handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.Code.ShouldBe("Habits.AlreadyCompletedToday");
        context.HabitEntries.DidNotReceive().Add(Arg.Any<HabitEntry>());
        await context.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_InactiveHabit_Should_Return_Failure()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var habitId = Guid.NewGuid();
        var habit = Habit.Create(userId, "Daily Exercise", "30 minutes", HabitFrequency.Daily);
        habit.Id = habitId;
        habit.Deactivate(); // Make habit inactive

        var context = CreateDbContext();
        var userContext = CreateUserContext(userId);

        // Setup inactive habit exists
        context.Habits.Returns(new[] { habit }.AsQueryable());

        var handler = new CompleteHabitCommandHandler(context, userContext);
        var command = new CompleteHabitCommand
        {
            HabitId = habitId,
            UserId = userId,
            Notes = "Trying to complete inactive habit"
        };

        // Act
        var result = await handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.Code.ShouldBe("Habits.NotFound");
        context.HabitEntries.DidNotReceive().Add(Arg.Any<HabitEntry>());
        await context.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }
}
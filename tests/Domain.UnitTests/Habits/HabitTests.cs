namespace Domain.UnitTests.Habits;

public class HabitTests
{
    [Fact]
    public void Create_Habit_Should_Set_Properties_Correctly()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var name = "Daily Exercise";
        var description = "30 minutes of exercise daily";
        var frequency = HabitFrequency.Daily;
        var startDate = DateTime.UtcNow.Date.AddDays(-1);

        // Act
        var habit = Habit.Create(userId, name, description, frequency, startDate);

        // Assert
        habit.Id.ShouldNotBe(Guid.Empty);
        habit.UserId.ShouldBe(userId);
        habit.Name.ShouldBe(name);
        habit.Description.ShouldBe(description);
        habit.Frequency.ShouldBe(frequency);
        habit.StartDate.ShouldBe(startDate);
        habit.IsActive.ShouldBeTrue();
        habit.CreatedAt.ShouldBeInRange(DateTime.UtcNow.AddSeconds(-1), DateTime.UtcNow.AddSeconds(1));
    }

    [Fact]
    public void Create_Habit_Without_StartDate_Should_Use_Today()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var name = "Daily Reading";
        var description = "Read for 30 minutes";
        var frequency = HabitFrequency.Daily;

        // Act
        var habit = Habit.Create(userId, name, description, frequency);

        // Assert
        habit.StartDate.ShouldBe(DateTime.UtcNow.Date);
    }

    [Fact]
    public void Create_Habit_Should_Raise_HabitCreatedDomainEvent()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var name = "Weekly Workout";
        var description = "Gym session";
        var frequency = HabitFrequency.Weekly;

        // Act
        var habit = Habit.Create(userId, name, description, frequency);

        // Assert
        habit.DomainEvents.ShouldHaveSingleItem();
        var domainEvent = habit.DomainEvents.First();
        domainEvent.ShouldBeOfType<HabitCreatedDomainEvent>();

        var habitCreatedEvent = (HabitCreatedDomainEvent)domainEvent;
        habitCreatedEvent.HabitId.ShouldBe(habit.Id);
        habitCreatedEvent.UserId.ShouldBe(userId);
    }

    [Fact]
    public void Update_Habit_Should_Update_Properties()
    {
        // Arrange
        var habit = Habit.Create(Guid.NewGuid(), "Original Name", "Original Description", HabitFrequency.Daily);
        var newName = "Updated Name";
        var newDescription = "Updated Description";
        var newFrequency = HabitFrequency.Weekly;

        // Act
        habit.Update(newName, newDescription, newFrequency);

        // Assert
        habit.Name.ShouldBe(newName);
        habit.Description.ShouldBe(newDescription);
        habit.Frequency.ShouldBe(newFrequency);
    }

    [Fact]
    public void Update_Habit_Should_Raise_HabitUpdatedDomainEvent()
    {
        // Arrange
        var habit = Habit.Create(Guid.NewGuid(), "Original Name", "Original Description", HabitFrequency.Daily);
        habit.ClearDomainEvents(); // Clear the creation event

        // Act
        habit.Update("Updated Name", "Updated Description", HabitFrequency.Weekly);

        // Assert
        habit.DomainEvents.ShouldHaveSingleItem();
        var domainEvent = habit.DomainEvents.First();
        domainEvent.ShouldBeOfType<HabitUpdatedDomainEvent>();

        var habitUpdatedEvent = (HabitUpdatedDomainEvent)domainEvent;
        habitUpdatedEvent.HabitId.ShouldBe(habit.Id);
        habitUpdatedEvent.UserId.ShouldBe(habit.UserId);
    }

    [Fact]
    public void Deactivate_Habit_Should_Set_IsActive_To_False()
    {
        // Arrange
        var habit = Habit.Create(Guid.NewGuid(), "Test Habit", "Test Description", HabitFrequency.Daily);
        habit.IsActive.ShouldBeTrue(); // Verify initial state

        // Act
        habit.Deactivate();

        // Assert
        habit.IsActive.ShouldBeFalse();
    }

    [Fact]
    public void Deactivate_Habit_Should_Raise_HabitDeactivatedDomainEvent()
    {
        // Arrange
        var habit = Habit.Create(Guid.NewGuid(), "Test Habit", "Test Description", HabitFrequency.Daily);
        habit.ClearDomainEvents(); // Clear the creation event

        // Act
        habit.Deactivate();

        // Assert
        habit.DomainEvents.ShouldHaveSingleItem();
        var domainEvent = habit.DomainEvents.First();
        domainEvent.ShouldBeOfType<HabitDeactivatedDomainEvent>();

        var habitDeactivatedEvent = (HabitDeactivatedDomainEvent)domainEvent;
        habitDeactivatedEvent.HabitId.ShouldBe(habit.Id);
        habitDeactivatedEvent.UserId.ShouldBe(habit.UserId);
    }

    [Theory]
    [InlineData(HabitFrequency.Daily)]
    [InlineData(HabitFrequency.Weekly)]
    [InlineData(HabitFrequency.Monthly)]
    public void Create_Habit_With_Different_Frequencies_Should_Work(HabitFrequency frequency)
    {
        // Arrange
        var userId = Guid.NewGuid();
        var name = "Test Habit";
        var description = "Test Description";

        // Act
        var habit = Habit.Create(userId, name, description, frequency);

        // Assert
        habit.Frequency.ShouldBe(frequency);
    }
}
namespace Domain.UnitTests.Habits;

public class HabitEntryTests
{
    [Fact]
    public void Create_HabitEntry_Should_Set_Properties_Correctly()
    {
        // Arrange
        var habitId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var notes = "Completed 30 minutes of exercise";

        // Act
        var entry = HabitEntry.Create(habitId, userId, notes);

        // Assert
        entry.Id.ShouldNotBe(Guid.Empty);
        entry.HabitId.ShouldBe(habitId);
        entry.UserId.ShouldBe(userId);
        entry.Notes.ShouldBe(notes);
        entry.CompletedAt.ShouldBeInRange(DateTime.UtcNow.AddSeconds(-1), DateTime.UtcNow.AddSeconds(1));
    }

    [Fact]
    public void Create_HabitEntry_Without_Notes_Should_Set_Notes_To_Null()
    {
        // Arrange
        var habitId = Guid.NewGuid();
        var userId = Guid.NewGuid();

        // Act
        var entry = HabitEntry.Create(habitId, userId);

        // Assert
        entry.Notes.ShouldBeNull();
    }

    [Fact]
    public void Create_HabitEntry_Should_Raise_HabitCompletedDomainEvent()
    {
        // Arrange
        var habitId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var notes = "Test completion";

        // Act
        var entry = HabitEntry.Create(habitId, userId, notes);

        // Assert
        entry.DomainEvents.ShouldHaveSingleItem();
        var domainEvent = entry.DomainEvents.First();
        domainEvent.ShouldBeOfType<HabitCompletedDomainEvent>();

        var habitCompletedEvent = (HabitCompletedDomainEvent)domainEvent;
        habitCompletedEvent.HabitId.ShouldBe(habitId);
        habitCompletedEvent.UserId.ShouldBe(userId);
        habitCompletedEvent.CompletedAt.ShouldBe(entry.CompletedAt);
    }

    [Fact]
    public void Create_HabitEntry_With_Empty_Guids_Should_Still_Create_Entry()
    {
        // Arrange
        var habitId = Guid.Empty;
        var userId = Guid.Empty;

        // Act
        var entry = HabitEntry.Create(habitId, userId);

        // Assert
        entry.ShouldNotBeNull();
        entry.HabitId.ShouldBe(habitId);
        entry.UserId.ShouldBe(userId);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("This is a longer note with more details about the habit completion")]
    public void Create_HabitEntry_With_Various_Notes_Should_Work(string notes)
    {
        // Arrange
        var habitId = Guid.NewGuid();
        var userId = Guid.NewGuid();

        // Act
        var entry = HabitEntry.Create(habitId, userId, notes);

        // Assert
        entry.Notes.ShouldBe(notes);
    }
}
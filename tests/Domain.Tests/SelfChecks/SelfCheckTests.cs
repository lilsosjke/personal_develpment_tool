using Domain.SelfChecks;

namespace Domain.Tests.SelfChecks;

public sealed class SelfCheckTests
{
    private readonly Guid _userId = Guid.NewGuid();
    private readonly DateTime _now = DateTime.UtcNow;

    [Fact]
    public void Create_Should_ReturnSuccess_WhenInputsAreValid()
    {
        // Arrange
        var checkDate = DateTime.Today;
        var mood = MoodLevel.Good;
        var motivation = MotivationLevel.High;
        var energy = EnergyLevel.High;
        var notes = "Feeling productive today";

        // Act
        var result = SelfCheck.Create(_userId, checkDate, mood, motivation, energy, notes, _now);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.UserId.ShouldBe(_userId);
        result.Value.CheckDate.ShouldBe(checkDate.Date);
        result.Value.Mood.ShouldBe(mood);
        result.Value.Motivation.ShouldBe(motivation);
        result.Value.Energy.ShouldBe(energy);
        result.Value.Notes.ShouldBe(notes);
        result.Value.CreatedAt.ShouldBe(_now);
    }

    [Fact]
    public void Create_Should_NormalizeCheckDateToDateOnly()
    {
        // Arrange
        var checkDate = new DateTime(2024, 1, 15, 14, 30, 45); // With time component
        var mood = MoodLevel.Neutral;
        var motivation = MotivationLevel.Neutral;
        var energy = EnergyLevel.Neutral;

        // Act
        var result = SelfCheck.Create(_userId, checkDate, mood, motivation, energy, null, _now);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.CheckDate.ShouldBe(new DateTime(2024, 1, 15)); // Time stripped
        result.Value.CheckDate.TimeOfDay.ShouldBe(TimeSpan.Zero);
    }

    [Fact]
    public void Create_Should_ReturnSuccess_WhenNotesAreNull()
    {
        // Arrange
        var checkDate = DateTime.Today;
        var mood = MoodLevel.Excellent;
        var motivation = MotivationLevel.VeryHigh;
        var energy = EnergyLevel.VeryHigh;
        string? notes = null;

        // Act
        var result = SelfCheck.Create(_userId, checkDate, mood, motivation, energy, notes, _now);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.Notes.ShouldBeNull();
    }

    [Fact]
    public void Create_Should_ReturnFailure_WhenNotesExceed500Characters()
    {
        // Arrange
        var checkDate = DateTime.Today;
        var mood = MoodLevel.Low;
        var motivation = MotivationLevel.Low;
        var energy = EnergyLevel.Low;
        var notes = new string('a', 501);

        // Act
        var result = SelfCheck.Create(_userId, checkDate, mood, motivation, energy, notes, _now);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.ShouldBe(SelfCheckErrors.InvalidNotes);
    }

    [Fact]
    public void Create_Should_ReturnSuccess_WhenNotesAreExactly500Characters()
    {
        // Arrange
        var checkDate = DateTime.Today;
        var mood = MoodLevel.Good;
        var motivation = MotivationLevel.High;
        var energy = EnergyLevel.High;
        var notes = new string('a', 500);

        // Act
        var result = SelfCheck.Create(_userId, checkDate, mood, motivation, energy, notes, _now);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.Notes.ShouldBe(notes);
    }

    [Theory]
    [InlineData(MoodLevel.VeryLow, MotivationLevel.VeryLow, EnergyLevel.VeryLow)]
    [InlineData(MoodLevel.Low, MotivationLevel.Low, EnergyLevel.Low)]
    [InlineData(MoodLevel.Neutral, MotivationLevel.Neutral, EnergyLevel.Neutral)]
    [InlineData(MoodLevel.Good, MotivationLevel.High, EnergyLevel.High)]
    [InlineData(MoodLevel.Excellent, MotivationLevel.VeryHigh, EnergyLevel.VeryHigh)]
    public void Create_Should_ReturnSuccess_ForAllValidLevelCombinations(
        MoodLevel mood,
        MotivationLevel motivation,
        EnergyLevel energy)
    {
        // Arrange
        var checkDate = DateTime.Today;

        // Act
        var result = SelfCheck.Create(_userId, checkDate, mood, motivation, energy, null, _now);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.Mood.ShouldBe(mood);
        result.Value.Motivation.ShouldBe(motivation);
        result.Value.Energy.ShouldBe(energy);
    }
}

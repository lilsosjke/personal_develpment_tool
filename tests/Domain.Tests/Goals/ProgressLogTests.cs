using Domain.Goals;

namespace Domain.Tests.Goals;

public sealed class ProgressLogTests
{
    private readonly Guid _goalId = Guid.NewGuid();
    private readonly Guid _userId = Guid.NewGuid();
    private readonly DateTime _now = DateTime.UtcNow;

    [Fact]
    public void Create_Should_ReturnSuccess_WhenInputsAreValid()
    {
        // Arrange
        var logDate = DateTime.Today;
        var progressValue = ProgressValue.CreateBoolean(true).Value;
        var notes = "Completed today's workout";

        // Act
        var result = ProgressLog.Create(_goalId, _userId, logDate, progressValue, notes, _now);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.GoalId.ShouldBe(_goalId);
        result.Value.UserId.ShouldBe(_userId);
        result.Value.LogDate.ShouldBe(logDate);
        result.Value.Value.ShouldBe(progressValue);
        result.Value.Notes.ShouldBe(notes);
        result.Value.CreatedAt.ShouldBe(_now);
    }

    [Fact]
    public void Create_Should_ReturnSuccess_WhenNotesAreNull()
    {
        // Arrange
        var logDate = DateTime.Today;
        var progressValue = ProgressValue.CreateBoolean(false).Value;
        string? notes = null;

        // Act
        var result = ProgressLog.Create(_goalId, _userId, logDate, progressValue, notes, _now);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.Notes.ShouldBeNull();
    }

    [Fact]
    public void Create_Should_ReturnFailure_WhenLogDateIsInFuture()
    {
        // Arrange
        var logDate = DateTime.Today.AddDays(1);
        var progressValue = ProgressValue.CreateBoolean(true).Value;
        var notes = "Future log";

        // Act
        var result = ProgressLog.Create(_goalId, _userId, logDate, progressValue, notes, _now);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.Code.ShouldBe("ProgressLog.InvalidDate");
    }

    [Fact]
    public void Create_Should_ReturnFailure_WhenNotesExceed500Characters()
    {
        // Arrange
        var logDate = DateTime.Today;
        var progressValue = ProgressValue.CreateBoolean(true).Value;
        var notes = new string('a', 501);

        // Act
        var result = ProgressLog.Create(_goalId, _userId, logDate, progressValue, notes, _now);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.Code.ShouldBe("ProgressLog.InvalidNotes");
    }

    [Fact]
    public void Create_Should_ReturnSuccess_WhenNotesAreExactly500Characters()
    {
        // Arrange
        var logDate = DateTime.Today;
        var progressValue = ProgressValue.CreatePercentage(75).Value;
        var notes = new string('a', 500);

        // Act
        var result = ProgressLog.Create(_goalId, _userId, logDate, progressValue, notes, _now);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.Notes.ShouldBe(notes);
    }
}

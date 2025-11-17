using Application.Progress.LogProgress;
using FluentValidation.TestHelper;

namespace Application.Tests.Progress;

public sealed class LogProgressCommandValidatorTests
{
    private readonly LogProgressCommandValidator _validator;

    public LogProgressCommandValidatorTests()
    {
        _validator = new LogProgressCommandValidator();
    }

    [Fact]
    public void Validate_Should_Pass_WhenBooleanProgressIsProvided()
    {
        // Arrange
        var command = new LogProgressCommand
        {
            GoalId = Guid.NewGuid(),
            UserId = Guid.NewGuid(),
            LogDate = DateTime.Today,
            IsCompleted = true,
            Notes = "Completed today"
        };

        // Act
        var result = _validator.TestValidate(command);

        // Assert
        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void Validate_Should_Pass_WhenPercentageProgressIsProvided()
    {
        // Arrange
        var command = new LogProgressCommand
        {
            GoalId = Guid.NewGuid(),
            UserId = Guid.NewGuid(),
            LogDate = DateTime.Today,
            PercentageCompleted = 75,
            Notes = "Made progress"
        };

        // Act
        var result = _validator.TestValidate(command);

        // Assert
        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void Validate_Should_Fail_WhenGoalIdIsEmpty()
    {
        // Arrange
        var command = new LogProgressCommand
        {
            GoalId = Guid.Empty,
            UserId = Guid.NewGuid(),
            LogDate = DateTime.Today,
            IsCompleted = true
        };

        // Act
        var result = _validator.TestValidate(command);

        // Assert
        result.ShouldHaveValidationErrorFor(c => c.GoalId);
    }

    [Fact]
    public void Validate_Should_Fail_WhenUserIdIsEmpty()
    {
        // Arrange
        var command = new LogProgressCommand
        {
            GoalId = Guid.NewGuid(),
            UserId = Guid.Empty,
            LogDate = DateTime.Today,
            IsCompleted = true
        };

        // Act
        var result = _validator.TestValidate(command);

        // Assert
        result.ShouldHaveValidationErrorFor(c => c.UserId);
    }

    [Fact]
    public void Validate_Should_Fail_WhenLogDateIsInFuture()
    {
        // Arrange
        var command = new LogProgressCommand
        {
            GoalId = Guid.NewGuid(),
            UserId = Guid.NewGuid(),
            LogDate = DateTime.Today.AddDays(1),
            IsCompleted = true
        };

        // Act
        var result = _validator.TestValidate(command);

        // Assert
        result.ShouldHaveValidationErrorFor(c => c.LogDate);
    }

    [Fact]
    public void Validate_Should_Fail_WhenPercentageIsNegative()
    {
        // Arrange
        var command = new LogProgressCommand
        {
            GoalId = Guid.NewGuid(),
            UserId = Guid.NewGuid(),
            LogDate = DateTime.Today,
            PercentageCompleted = -10
        };

        // Act
        var result = _validator.TestValidate(command);

        // Assert
        result.ShouldHaveValidationErrorFor(c => c.PercentageCompleted);
    }

    [Fact]
    public void Validate_Should_Fail_WhenPercentageExceeds100()
    {
        // Arrange
        var command = new LogProgressCommand
        {
            GoalId = Guid.NewGuid(),
            UserId = Guid.NewGuid(),
            LogDate = DateTime.Today,
            PercentageCompleted = 150
        };

        // Act
        var result = _validator.TestValidate(command);

        // Assert
        result.ShouldHaveValidationErrorFor(c => c.PercentageCompleted);
    }

    [Fact]
    public void Validate_Should_Fail_WhenNeitherBooleanNorPercentageProvided()
    {
        // Arrange
        var command = new LogProgressCommand
        {
            GoalId = Guid.NewGuid(),
            UserId = Guid.NewGuid(),
            LogDate = DateTime.Today,
            Notes = "No progress value"
        };

        // Act
        var result = _validator.TestValidate(command);

        // Assert
        result.ShouldHaveValidationErrorFor(c => c);
    }

    [Fact]
    public void Validate_Should_Fail_WhenNotesExceed500Characters()
    {
        // Arrange
        var command = new LogProgressCommand
        {
            GoalId = Guid.NewGuid(),
            UserId = Guid.NewGuid(),
            LogDate = DateTime.Today,
            IsCompleted = true,
            Notes = new string('a', 501)
        };

        // Act
        var result = _validator.TestValidate(command);

        // Assert
        result.ShouldHaveValidationErrorFor(c => c.Notes);
    }
}

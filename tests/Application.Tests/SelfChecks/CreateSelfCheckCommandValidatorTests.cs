using Application.SelfChecks.Create;
using Domain.SelfChecks;
using FluentValidation.TestHelper;

namespace Application.Tests.SelfChecks;

public sealed class CreateSelfCheckCommandValidatorTests
{
    private readonly CreateSelfCheckCommandValidator _validator;

    public CreateSelfCheckCommandValidatorTests()
    {
        _validator = new CreateSelfCheckCommandValidator();
    }

    [Fact]
    public void Validate_Should_Pass_WhenCommandIsValid()
    {
        // Arrange
        var command = new CreateSelfCheckCommand
        {
            UserId = Guid.NewGuid(),
            CheckDate = DateTime.Today,
            Mood = MoodLevel.Good,
            Motivation = MotivationLevel.High,
            Energy = EnergyLevel.High,
            Notes = "Feeling great today"
        };

        // Act
        var result = _validator.TestValidate(command);

        // Assert
        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void Validate_Should_Fail_WhenUserIdIsEmpty()
    {
        // Arrange
        var command = new CreateSelfCheckCommand
        {
            UserId = Guid.Empty,
            CheckDate = DateTime.Today,
            Mood = MoodLevel.Good,
            Motivation = MotivationLevel.High,
            Energy = EnergyLevel.High
        };

        // Act
        var result = _validator.TestValidate(command);

        // Assert
        result.ShouldHaveValidationErrorFor(c => c.UserId);
    }

    [Fact]
    public void Validate_Should_Fail_WhenCheckDateIsEmpty()
    {
        // Arrange
        var command = new CreateSelfCheckCommand
        {
            UserId = Guid.NewGuid(),
            CheckDate = default,
            Mood = MoodLevel.Good,
            Motivation = MotivationLevel.High,
            Energy = EnergyLevel.High
        };

        // Act
        var result = _validator.TestValidate(command);

        // Assert
        result.ShouldHaveValidationErrorFor(c => c.CheckDate);
    }

    [Fact]
    public void Validate_Should_Fail_WhenNotesExceed500Characters()
    {
        // Arrange
        var command = new CreateSelfCheckCommand
        {
            UserId = Guid.NewGuid(),
            CheckDate = DateTime.Today,
            Mood = MoodLevel.Good,
            Motivation = MotivationLevel.High,
            Energy = EnergyLevel.High,
            Notes = new string('a', 501)
        };

        // Act
        var result = _validator.TestValidate(command);

        // Assert
        result.ShouldHaveValidationErrorFor(c => c.Notes);
    }

    [Fact]
    public void Validate_Should_Pass_WhenNotesAreNull()
    {
        // Arrange
        var command = new CreateSelfCheckCommand
        {
            UserId = Guid.NewGuid(),
            CheckDate = DateTime.Today,
            Mood = MoodLevel.Good,
            Motivation = MotivationLevel.High,
            Energy = EnergyLevel.High,
            Notes = null
        };

        // Act
        var result = _validator.TestValidate(command);

        // Assert
        result.ShouldNotHaveValidationErrorFor(c => c.Notes);
    }
}

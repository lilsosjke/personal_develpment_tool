using Application.Habits.Create;
using FluentValidation.TestHelper;

namespace Application.UnitTests.Habits.Validators;

public class CreateHabitCommandValidatorTests
{
    private readonly CreateHabitCommandValidator _validator = new();

    [Fact]
    public void Validate_ValidCommand_Should_Pass()
    {
        // Arrange
        var command = new CreateHabitCommand
        {
            UserId = Guid.NewGuid(),
            Name = "Daily Exercise",
            Description = "30 minutes of exercise",
            Frequency = HabitFrequency.Daily,
            StartDate = DateTime.Today
        };

        // Act
        var result = _validator.TestValidate(command);

        // Assert
        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void Validate_EmptyUserId_Should_Fail()
    {
        // Arrange
        var command = new CreateHabitCommand
        {
            UserId = Guid.Empty,
            Name = "Daily Exercise",
            Description = "30 minutes of exercise",
            Frequency = HabitFrequency.Daily
        };

        // Act
        var result = _validator.TestValidate(command);

        // Assert
        result.ShouldHaveValidationErrorFor(c => c.UserId);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void Validate_InvalidName_Should_Fail(string name)
    {
        // Arrange
        var command = new CreateHabitCommand
        {
            UserId = Guid.NewGuid(),
            Name = name,
            Description = "Valid Description",
            Frequency = HabitFrequency.Daily
        };

        // Act
        var result = _validator.TestValidate(command);

        // Assert
        result.ShouldHaveValidationErrorFor(c => c.Name);
    }

    [Fact]
    public void Validate_NameTooLong_Should_Fail()
    {
        // Arrange
        var command = new CreateHabitCommand
        {
            UserId = Guid.NewGuid(),
            Name = new string('a', 101), // 101 characters
            Description = "Valid Description",
            Frequency = HabitFrequency.Daily
        };

        // Act
        var result = _validator.TestValidate(command);

        // Assert
        result.ShouldHaveValidationErrorFor(c => c.Name);
    }

    [Fact]
    public void Validate_DescriptionTooLong_Should_Fail()
    {
        // Arrange
        var command = new CreateHabitCommand
        {
            UserId = Guid.NewGuid(),
            Name = "Valid Name",
            Description = new string('a', 501), // 501 characters
            Frequency = HabitFrequency.Daily
        };

        // Act
        var result = _validator.TestValidate(command);

        // Assert
        result.ShouldHaveValidationErrorFor(c => c.Description);
    }

    [Theory]
    [InlineData(HabitFrequency.Daily)]
    [InlineData(HabitFrequency.Weekly)]
    [InlineData(HabitFrequency.Monthly)]
    public void Validate_ValidFrequency_Should_Pass(HabitFrequency frequency)
    {
        // Arrange
        var command = new CreateHabitCommand
        {
            UserId = Guid.NewGuid(),
            Name = "Valid Name",
            Description = "Valid Description",
            Frequency = frequency
        };

        // Act
        var result = _validator.TestValidate(command);

        // Assert
        result.ShouldNotHaveValidationErrorFor(c => c.Frequency);
    }

    [Fact]
    public void Validate_StartDateTooFarInPast_Should_Fail()
    {
        // Arrange
        var command = new CreateHabitCommand
        {
            UserId = Guid.NewGuid(),
            Name = "Valid Name",
            Description = "Valid Description",
            Frequency = HabitFrequency.Daily,
            StartDate = DateTime.Today.AddYears(-2) // 2 years ago
        };

        // Act
        var result = _validator.TestValidate(command);

        // Assert
        result.ShouldHaveValidationErrorFor(c => c.StartDate);
    }

    [Fact]
    public void Validate_StartDateWithinOneYear_Should_Pass()
    {
        // Arrange
        var command = new CreateHabitCommand
        {
            UserId = Guid.NewGuid(),
            Name = "Valid Name",
            Description = "Valid Description",
            Frequency = HabitFrequency.Daily,
            StartDate = DateTime.Today.AddMonths(-6) // 6 months ago
        };

        // Act
        var result = _validator.TestValidate(command);

        // Assert
        result.ShouldNotHaveValidationErrorFor(c => c.StartDate);
    }

    [Fact]
    public void Validate_NoStartDate_Should_Pass()
    {
        // Arrange
        var command = new CreateHabitCommand
        {
            UserId = Guid.NewGuid(),
            Name = "Valid Name",
            Description = "Valid Description",
            Frequency = HabitFrequency.Daily,
            StartDate = null
        };

        // Act
        var result = _validator.TestValidate(command);

        // Assert
        result.ShouldNotHaveValidationErrorFor(c => c.StartDate);
    }
}
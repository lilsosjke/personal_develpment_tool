using Application.Goals.Create;
using Domain.Goals;
using FluentValidation.TestHelper;

namespace Application.Tests.Goals;

public sealed class CreateGoalCommandValidatorTests
{
    private readonly CreateGoalCommandValidator _validator;

    public CreateGoalCommandValidatorTests()
    {
        _validator = new CreateGoalCommandValidator();
    }

    [Fact]
    public void Validate_Should_Pass_WhenCommandIsValid()
    {
        // Arrange
        var command = new CreateGoalCommand
        {
            UserId = Guid.NewGuid(),
            Title = "Exercise Daily",
            Description = "Exercise for 30 minutes every day",
            Category = GoalCategory.Fitness,
            Frequency = GoalFrequency.Daily,
            StartDate = DateTime.Today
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
        var command = new CreateGoalCommand
        {
            UserId = Guid.Empty,
            Title = "Exercise Daily",
            Description = "Exercise for 30 minutes",
            Category = GoalCategory.Fitness,
            Frequency = GoalFrequency.Daily,
            StartDate = DateTime.Today
        };

        // Act
        var result = _validator.TestValidate(command);

        // Assert
        result.ShouldHaveValidationErrorFor(c => c.UserId);
    }

    [Fact]
    public void Validate_Should_Fail_WhenTitleIsEmpty()
    {
        // Arrange
        var command = new CreateGoalCommand
        {
            UserId = Guid.NewGuid(),
            Title = "",
            Description = "Exercise for 30 minutes",
            Category = GoalCategory.Fitness,
            Frequency = GoalFrequency.Daily,
            StartDate = DateTime.Today
        };

        // Act
        var result = _validator.TestValidate(command);

        // Assert
        result.ShouldHaveValidationErrorFor(c => c.Title);
    }

    [Fact]
    public void Validate_Should_Fail_WhenTitleExceeds200Characters()
    {
        // Arrange
        var command = new CreateGoalCommand
        {
            UserId = Guid.NewGuid(),
            Title = new string('a', 201),
            Description = "Exercise for 30 minutes",
            Category = GoalCategory.Fitness,
            Frequency = GoalFrequency.Daily,
            StartDate = DateTime.Today
        };

        // Act
        var result = _validator.TestValidate(command);

        // Assert
        result.ShouldHaveValidationErrorFor(c => c.Title);
    }

    [Fact]
    public void Validate_Should_Fail_WhenDescriptionExceeds1000Characters()
    {
        // Arrange
        var command = new CreateGoalCommand
        {
            UserId = Guid.NewGuid(),
            Title = "Exercise Daily",
            Description = new string('a', 1001),
            Category = GoalCategory.Fitness,
            Frequency = GoalFrequency.Daily,
            StartDate = DateTime.Today
        };

        // Act
        var result = _validator.TestValidate(command);

        // Assert
        result.ShouldHaveValidationErrorFor(c => c.Description);
    }

    [Fact]
    public void Validate_Should_Fail_WhenStartDateIsTooOld()
    {
        // Arrange
        var command = new CreateGoalCommand
        {
            UserId = Guid.NewGuid(),
            Title = "Exercise Daily",
            Description = "Exercise for 30 minutes",
            Category = GoalCategory.Fitness,
            Frequency = GoalFrequency.Daily,
            StartDate = DateTime.Today.AddYears(-2)
        };

        // Act
        var result = _validator.TestValidate(command);

        // Assert
        result.ShouldHaveValidationErrorFor(c => c.StartDate);
    }

    [Fact]
    public void Validate_Should_Pass_WhenDescriptionIsEmpty()
    {
        // Arrange
        var command = new CreateGoalCommand
        {
            UserId = Guid.NewGuid(),
            Title = "Exercise Daily",
            Description = "",
            Category = GoalCategory.Fitness,
            Frequency = GoalFrequency.Daily,
            StartDate = DateTime.Today
        };

        // Act
        var result = _validator.TestValidate(command);

        // Assert
        result.ShouldNotHaveValidationErrorFor(c => c.Description);
    }
}

using Domain.Goals;

namespace Domain.Tests.Goals;

public sealed class GoalTests
{
    private readonly Guid _userId = Guid.NewGuid();
    private readonly DateTime _now = DateTime.UtcNow;

    [Fact]
    public void Create_Should_ReturnSuccess_WhenInputsAreValid()
    {
        // Arrange
        var title = "Exercise Daily";
        var description = "Exercise for 30 minutes every day";
        var category = GoalCategory.Fitness;
        var frequency = GoalFrequency.Daily;
        var startDate = DateTime.Today;

        // Act
        var result = Goal.Create(_userId, title, description, category, frequency, startDate, _now);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.Title.ShouldBe(title);
        result.Value.Description.ShouldBe(description);
        result.Value.Category.ShouldBe(category);
        result.Value.Frequency.ShouldBe(frequency);
        result.Value.StartDate.ShouldBe(startDate);
        result.Value.UserId.ShouldBe(_userId);
        result.Value.IsActive.ShouldBeTrue();
        result.Value.CreatedAt.ShouldBe(_now);
        result.Value.EndDate.ShouldBeNull();
        result.Value.UpdatedAt.ShouldBeNull();
    }

    [Fact]
    public void Create_Should_ReturnFailure_WhenTitleIsEmpty()
    {
        // Arrange
        var title = "";
        var description = "Test description";
        var category = GoalCategory.Health;
        var frequency = GoalFrequency.Daily;
        var startDate = DateTime.Today;

        // Act
        var result = Goal.Create(_userId, title, description, category, frequency, startDate, _now);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.ShouldBe(GoalErrors.InvalidTitle);
    }

    [Fact]
    public void Create_Should_ReturnFailure_WhenTitleIsWhitespace()
    {
        // Arrange
        var title = "   ";
        var description = "Test description";
        var category = GoalCategory.Learning;
        var frequency = GoalFrequency.Weekly;
        var startDate = DateTime.Today;

        // Act
        var result = Goal.Create(_userId, title, description, category, frequency, startDate, _now);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.ShouldBe(GoalErrors.InvalidTitle);
    }

    [Fact]
    public void Create_Should_ReturnFailure_WhenTitleExceeds200Characters()
    {
        // Arrange
        var title = new string('a', 201);
        var description = "Test description";
        var category = GoalCategory.Career;
        var frequency = GoalFrequency.Monthly;
        var startDate = DateTime.Today;

        // Act
        var result = Goal.Create(_userId, title, description, category, frequency, startDate, _now);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.ShouldBe(GoalErrors.InvalidTitle);
    }

    [Fact]
    public void Create_Should_ReturnFailure_WhenDescriptionExceeds1000Characters()
    {
        // Arrange
        var title = "Valid Title";
        var description = new string('a', 1001);
        var category = GoalCategory.Finance;
        var frequency = GoalFrequency.Daily;
        var startDate = DateTime.Today;

        // Act
        var result = Goal.Create(_userId, title, description, category, frequency, startDate, _now);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.ShouldBe(GoalErrors.InvalidDescription);
    }

    [Fact]
    public void Create_Should_ReturnSuccess_WhenDescriptionIsNull()
    {
        // Arrange
        var title = "Valid Title";
        var category = GoalCategory.Hobbies;
        var frequency = GoalFrequency.Weekly;
        var startDate = DateTime.Today;

        // Act
        var result = Goal.Create(_userId, title, null!, category, frequency, startDate, _now);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.Description.ShouldBe(string.Empty);
    }

    [Fact]
    public void Update_Should_ReturnSuccess_WhenInputsAreValid()
    {
        // Arrange
        var goal = Goal.Create(_userId, "Original Title", "Original Description",
            GoalCategory.Health, GoalFrequency.Daily, DateTime.Today, _now).Value;

        var newTitle = "Updated Title";
        var newDescription = "Updated Description";
        var newCategory = GoalCategory.Fitness;
        var newFrequency = GoalFrequency.Weekly;
        var updatedAt = _now.AddDays(1);

        // Act
        var result = goal.Update(newTitle, newDescription, newCategory, newFrequency, updatedAt);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        goal.Title.ShouldBe(newTitle);
        goal.Description.ShouldBe(newDescription);
        goal.Category.ShouldBe(newCategory);
        goal.Frequency.ShouldBe(newFrequency);
        goal.UpdatedAt.ShouldBe(updatedAt);
    }

    [Fact]
    public void Update_Should_ReturnFailure_WhenTitleIsEmpty()
    {
        // Arrange
        var goal = Goal.Create(_userId, "Original Title", "Original Description",
            GoalCategory.Health, GoalFrequency.Daily, DateTime.Today, _now).Value;

        var newTitle = "";
        var newDescription = "Updated Description";
        var updatedAt = _now.AddDays(1);

        // Act
        var result = goal.Update(newTitle, newDescription, GoalCategory.Fitness, GoalFrequency.Weekly, updatedAt);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.ShouldBe(GoalErrors.InvalidTitle);
    }

    [Fact]
    public void Update_Should_ReturnFailure_WhenTitleExceeds200Characters()
    {
        // Arrange
        var goal = Goal.Create(_userId, "Original Title", "Original Description",
            GoalCategory.Health, GoalFrequency.Daily, DateTime.Today, _now).Value;

        var newTitle = new string('a', 201);
        var updatedAt = _now.AddDays(1);

        // Act
        var result = goal.Update(newTitle, "Description", GoalCategory.Fitness, GoalFrequency.Weekly, updatedAt);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.ShouldBe(GoalErrors.InvalidTitle);
    }

    [Fact]
    public void Update_Should_ReturnFailure_WhenDescriptionExceeds1000Characters()
    {
        // Arrange
        var goal = Goal.Create(_userId, "Original Title", "Original Description",
            GoalCategory.Health, GoalFrequency.Daily, DateTime.Today, _now).Value;

        var newDescription = new string('a', 1001);
        var updatedAt = _now.AddDays(1);

        // Act
        var result = goal.Update("Valid Title", newDescription, GoalCategory.Fitness, GoalFrequency.Weekly, updatedAt);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.ShouldBe(GoalErrors.InvalidDescription);
    }

    [Fact]
    public void Deactivate_Should_SetIsActiveToFalse_AndSetEndDate()
    {
        // Arrange
        var goal = Goal.Create(_userId, "Test Goal", "Test Description",
            GoalCategory.Health, GoalFrequency.Daily, DateTime.Today, _now).Value;

        var deactivatedAt = _now.AddDays(7);

        // Act
        var result = goal.Deactivate(deactivatedAt);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        goal.IsActive.ShouldBeFalse();
        goal.EndDate.ShouldBe(deactivatedAt);
        goal.UpdatedAt.ShouldBe(deactivatedAt);
    }
}

namespace Domain.UnitTests.Assessments;

public class GeneratedAdviceTests
{
    [Fact]
    public void Create_GeneratedAdvice_Should_Set_Properties_Correctly()
    {
        // Arrange
        var assessmentId = Guid.NewGuid();
        var type = AdviceType.ActionableTask;
        var category = AdviceCategory.Health;
        var title = "Exercise More";
        var content = "Regular exercise improves mood and energy levels";
        var actionableTask = "Go for a 30-minute walk daily";
        var taskDueDate = DateTime.UtcNow.AddDays(7);

        // Act
        var advice = GeneratedAdvice.Create(
            assessmentId, type, category, title, content, actionableTask, taskDueDate);

        // Assert
        advice.Id.ShouldNotBe(Guid.Empty);
        advice.AssessmentId.ShouldBe(assessmentId);
        advice.Type.ShouldBe(type);
        advice.Category.ShouldBe(category);
        advice.Title.ShouldBe(title);
        advice.Content.ShouldBe(content);
        advice.ActionableTask.ShouldBe(actionableTask);
        advice.TaskDueDate.ShouldBe(taskDueDate);
        advice.Status.ShouldBe(AdviceStatus.Active);
        advice.GeneratedAt.ShouldBeInRange(DateTime.UtcNow.AddSeconds(-1), DateTime.UtcNow.AddSeconds(1));
        advice.CompletedAt.ShouldBeNull();
    }

    [Fact]
    public void Create_GeneratedAdvice_Without_ActionableTask_Should_Work()
    {
        // Arrange
        var assessmentId = Guid.NewGuid();

        // Act
        var advice = GeneratedAdvice.Create(
            assessmentId, AdviceType.MotivationalTip, AdviceCategory.Mood,
            "Stay Positive", "Positive thinking can improve your overall wellbeing");

        // Assert
        advice.ActionableTask.ShouldBeNull();
        advice.TaskDueDate.ShouldBeNull();
    }

    [Fact]
    public void Create_GeneratedAdvice_Should_Raise_AdviceGeneratedDomainEvent()
    {
        // Arrange
        var assessmentId = Guid.NewGuid();
        var type = AdviceType.HabitSuggestion;
        var category = AdviceCategory.Productivity;

        // Act
        var advice = GeneratedAdvice.Create(
            assessmentId, type, category, "Test Title", "Test Content");

        // Assert
        advice.DomainEvents.ShouldHaveSingleItem();
        var domainEvent = advice.DomainEvents.First();
        domainEvent.ShouldBeOfType<AdviceGeneratedDomainEvent>();

        var generatedEvent = (AdviceGeneratedDomainEvent)domainEvent;
        generatedEvent.AdviceId.ShouldBe(advice.Id);
        generatedEvent.AssessmentId.ShouldBe(assessmentId);
        generatedEvent.Type.ShouldBe(type);
        generatedEvent.Category.ShouldBe(category);
    }

    [Fact]
    public void MarkAsCompleted_Should_Set_Status_And_CompletedAt()
    {
        // Arrange
        var advice = GeneratedAdvice.Create(
            Guid.NewGuid(), AdviceType.ActionableTask, AdviceCategory.Health,
            "Exercise", "Go for a walk", "Walk for 30 minutes", DateTime.UtcNow.AddDays(1));
        advice.ClearDomainEvents();

        // Act
        advice.MarkAsCompleted();

        // Assert
        advice.Status.ShouldBe(AdviceStatus.Completed);
        advice.CompletedAt.ShouldNotBeNull();
        advice.CompletedAt.ShouldBeInRange(DateTime.UtcNow.AddSeconds(-1), DateTime.UtcNow.AddSeconds(1));
    }

    [Fact]
    public void MarkAsCompleted_Should_Raise_AdviceCompletedDomainEvent()
    {
        // Arrange
        var advice = GeneratedAdvice.Create(
            Guid.NewGuid(), AdviceType.ActionableTask, AdviceCategory.Health,
            "Exercise", "Go for a walk");
        advice.ClearDomainEvents();

        // Act
        advice.MarkAsCompleted();

        // Assert
        advice.DomainEvents.ShouldHaveSingleItem();
        var domainEvent = advice.DomainEvents.First();
        domainEvent.ShouldBeOfType<AdviceCompletedDomainEvent>();

        var completedEvent = (AdviceCompletedDomainEvent)domainEvent;
        completedEvent.AdviceId.ShouldBe(advice.Id);
        completedEvent.AssessmentId.ShouldBe(advice.AssessmentId);
    }

    [Fact]
    public void MarkAsCompleted_When_Already_Completed_Should_Not_Change_CompletedAt()
    {
        // Arrange
        var advice = GeneratedAdvice.Create(
            Guid.NewGuid(), AdviceType.ActionableTask, AdviceCategory.Health,
            "Exercise", "Go for a walk");

        advice.MarkAsCompleted();
        var firstCompletedAt = advice.CompletedAt;
        advice.ClearDomainEvents();

        // Wait a bit to ensure time difference would be detectable
        await Task.Delay(10);

        // Act
        advice.MarkAsCompleted();

        // Assert
        advice.CompletedAt.ShouldBe(firstCompletedAt); // Should not change
        advice.DomainEvents.ShouldBeEmpty(); // No new event should be raised
    }

    [Fact]
    public void Dismiss_Should_Set_Status_To_Dismissed()
    {
        // Arrange
        var advice = GeneratedAdvice.Create(
            Guid.NewGuid(), AdviceType.MotivationalTip, AdviceCategory.Mood,
            "Stay Positive", "Think positive thoughts");
        advice.ClearDomainEvents();

        // Act
        advice.Dismiss();

        // Assert
        advice.Status.ShouldBe(AdviceStatus.Dismissed);
    }

    [Fact]
    public void Dismiss_Should_Raise_AdviceDismissedDomainEvent()
    {
        // Arrange
        var advice = GeneratedAdvice.Create(
            Guid.NewGuid(), AdviceType.MotivationalTip, AdviceCategory.Mood,
            "Stay Positive", "Think positive thoughts");
        advice.ClearDomainEvents();

        // Act
        advice.Dismiss();

        // Assert
        advice.DomainEvents.ShouldHaveSingleItem();
        var domainEvent = advice.DomainEvents.First();
        domainEvent.ShouldBeOfType<AdviceDismissedDomainEvent>();

        var dismissedEvent = (AdviceDismissedDomainEvent)domainEvent;
        dismissedEvent.AdviceId.ShouldBe(advice.Id);
        dismissedEvent.AssessmentId.ShouldBe(advice.AssessmentId);
    }

    [Fact]
    public void Dismiss_When_Already_Completed_Should_Not_Change_Status()
    {
        // Arrange
        var advice = GeneratedAdvice.Create(
            Guid.NewGuid(), AdviceType.ActionableTask, AdviceCategory.Health,
            "Exercise", "Go for a walk");

        advice.MarkAsCompleted();
        advice.ClearDomainEvents();

        // Act
        advice.Dismiss();

        // Assert
        advice.Status.ShouldBe(AdviceStatus.Completed); // Should remain completed
        advice.DomainEvents.ShouldBeEmpty(); // No event should be raised
    }

    [Fact]
    public void ExpireIfOverdue_Should_Set_Status_To_Expired_When_Overdue()
    {
        // Arrange
        var pastDueDate = DateTime.UtcNow.AddDays(-1); // Yesterday
        var advice = GeneratedAdvice.Create(
            Guid.NewGuid(), AdviceType.ActionableTask, AdviceCategory.Health,
            "Exercise", "Go for a walk", "Walk for 30 minutes", pastDueDate);
        advice.ClearDomainEvents();

        // Act
        advice.ExpireIfOverdue();

        // Assert
        advice.Status.ShouldBe(AdviceStatus.Expired);
    }

    [Fact]
    public void ExpireIfOverdue_Should_Raise_AdviceExpiredDomainEvent_When_Overdue()
    {
        // Arrange
        var pastDueDate = DateTime.UtcNow.AddDays(-1);
        var advice = GeneratedAdvice.Create(
            Guid.NewGuid(), AdviceType.ActionableTask, AdviceCategory.Health,
            "Exercise", "Go for a walk", "Walk for 30 minutes", pastDueDate);
        advice.ClearDomainEvents();

        // Act
        advice.ExpireIfOverdue();

        // Assert
        advice.DomainEvents.ShouldHaveSingleItem();
        var domainEvent = advice.DomainEvents.First();
        domainEvent.ShouldBeOfType<AdviceExpiredDomainEvent>();

        var expiredEvent = (AdviceExpiredDomainEvent)domainEvent;
        expiredEvent.AdviceId.ShouldBe(advice.Id);
        expiredEvent.AssessmentId.ShouldBe(advice.AssessmentId);
    }

    [Fact]
    public void ExpireIfOverdue_Should_Not_Change_Status_When_Not_Overdue()
    {
        // Arrange
        var futureDueDate = DateTime.UtcNow.AddDays(1); // Tomorrow
        var advice = GeneratedAdvice.Create(
            Guid.NewGuid(), AdviceType.ActionableTask, AdviceCategory.Health,
            "Exercise", "Go for a walk", "Walk for 30 minutes", futureDueDate);
        advice.ClearDomainEvents();

        // Act
        advice.ExpireIfOverdue();

        // Assert
        advice.Status.ShouldBe(AdviceStatus.Active); // Should remain active
        advice.DomainEvents.ShouldBeEmpty(); // No event should be raised
    }

    [Fact]
    public void ExpireIfOverdue_Should_Not_Change_Status_When_No_Due_Date()
    {
        // Arrange
        var advice = GeneratedAdvice.Create(
            Guid.NewGuid(), AdviceType.MotivationalTip, AdviceCategory.Mood,
            "Stay Positive", "Think positive thoughts"); // No due date
        advice.ClearDomainEvents();

        // Act
        advice.ExpireIfOverdue();

        // Assert
        advice.Status.ShouldBe(AdviceStatus.Active); // Should remain active
        advice.DomainEvents.ShouldBeEmpty(); // No event should be raised
    }

    [Fact]
    public void ExpireIfOverdue_Should_Not_Change_Status_When_Not_Active()
    {
        // Arrange
        var pastDueDate = DateTime.UtcNow.AddDays(-1);
        var advice = GeneratedAdvice.Create(
            Guid.NewGuid(), AdviceType.ActionableTask, AdviceCategory.Health,
            "Exercise", "Go for a walk", "Walk for 30 minutes", pastDueDate);

        advice.MarkAsCompleted(); // Change status to completed
        advice.ClearDomainEvents();

        // Act
        advice.ExpireIfOverdue();

        // Assert
        advice.Status.ShouldBe(AdviceStatus.Completed); // Should remain completed
        advice.DomainEvents.ShouldBeEmpty(); // No event should be raised
    }

    [Theory]
    [InlineData("Walk for 30 minutes", true)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void IsActionable_Should_Return_Correct_Result(string? actionableTask, bool expectedResult)
    {
        // Arrange
        var advice = GeneratedAdvice.Create(
            Guid.NewGuid(), AdviceType.ActionableTask, AdviceCategory.Health,
            "Exercise", "Go for a walk", actionableTask);

        // Act
        var result = advice.IsActionable();

        // Assert
        result.ShouldBe(expectedResult);
    }

    [Theory]
    [InlineData(-1, true)]  // Yesterday
    [InlineData(0, false)]  // Today (not overdue yet)
    [InlineData(1, false)]  // Tomorrow
    public void IsOverdue_Should_Return_Correct_Result(int daysFromNow, bool expectedResult)
    {
        // Arrange
        var dueDate = DateTime.UtcNow.AddDays(daysFromNow);
        var advice = GeneratedAdvice.Create(
            Guid.NewGuid(), AdviceType.ActionableTask, AdviceCategory.Health,
            "Exercise", "Go for a walk", "Walk for 30 minutes", dueDate);

        // Act
        var result = advice.IsOverdue();

        // Assert
        result.ShouldBe(expectedResult);
    }

    [Fact]
    public void IsOverdue_Should_Return_False_When_No_Due_Date()
    {
        // Arrange
        var advice = GeneratedAdvice.Create(
            Guid.NewGuid(), AdviceType.MotivationalTip, AdviceCategory.Mood,
            "Stay Positive", "Think positive thoughts"); // No due date

        // Act
        var result = advice.IsOverdue();

        // Assert
        result.ShouldBeFalse();
    }

    [Theory]
    [InlineData(AdviceStatus.Active, true)]
    [InlineData(AdviceStatus.Completed, false)]
    [InlineData(AdviceStatus.Dismissed, false)]
    [InlineData(AdviceStatus.Expired, false)]
    public void IsActive_Should_Return_Correct_Result(AdviceStatus status, bool expectedResult)
    {
        // Arrange
        var advice = GeneratedAdvice.Create(
            Guid.NewGuid(), AdviceType.MotivationalTip, AdviceCategory.Mood,
            "Stay Positive", "Think positive thoughts");

        // Manually set status for testing (in real code, this would be done through methods)
        if (status == AdviceStatus.Completed)
            advice.MarkAsCompleted();
        else if (status == AdviceStatus.Dismissed)
            advice.Dismiss();
        else if (status == AdviceStatus.Expired)
        {
            // Create with past due date and expire
            var expiredAdvice = GeneratedAdvice.Create(
                Guid.NewGuid(), AdviceType.ActionableTask, AdviceCategory.Health,
                "Test", "Test", "Test", DateTime.UtcNow.AddDays(-1));
            expiredAdvice.ExpireIfOverdue();
            advice = expiredAdvice;
        }

        // Act
        var result = advice.IsActive();

        // Assert
        result.ShouldBe(expectedResult);
    }
}
using Application.Abstractions.Data;
using Domain.Goals;
using Domain.SelfChecks;
using Infrastructure.Services;
using SharedKernel;

namespace Application.Tests.Services;

public sealed class MockAiAssistantServiceTests
{
    private readonly IGoalRepository _goalRepository;
    private readonly IProgressLogRepository _progressLogRepository;
    private readonly ISelfCheckRepository _selfCheckRepository;
    private readonly MockAiAssistantService _service;
    private readonly Guid _userId = Guid.NewGuid();
    private readonly DateTime _now = new(2024, 1, 15, 10, 0, 0, DateTimeKind.Utc);

    public MockAiAssistantServiceTests()
    {
        _goalRepository = Substitute.For<IGoalRepository>();
        _progressLogRepository = Substitute.For<IProgressLogRepository>();
        _selfCheckRepository = Substitute.For<ISelfCheckRepository>();

        _service = new MockAiAssistantService(
            _goalRepository,
            _progressLogRepository,
            _selfCheckRepository);
    }

    [Fact]
    public async Task GetPersonalizedAdviceAsync_Should_ReturnAdvice_WhenUserHasHighCompletionRate()
    {
        // Arrange
        var goal = Goal.Create(_userId, "Test Goal", "Description",
            GoalCategory.Health, GoalFrequency.Daily, DateTime.Today, _now).Value;

        _goalRepository.GetByUserIdAsync(_userId, true, Arg.Any<CancellationToken>())
            .Returns(new List<Goal> { goal });

        var progressValue = ProgressValue.CreateBoolean(true).Value;
        var progressLogs = new List<ProgressLog>
        {
            ProgressLog.Create(goal.Id, _userId, DateTime.Today, progressValue, null, _now).Value,
            ProgressLog.Create(goal.Id, _userId, DateTime.Today.AddDays(-1), progressValue, null, _now).Value,
            ProgressLog.Create(goal.Id, _userId, DateTime.Today.AddDays(-2), progressValue, null, _now).Value
        };

        _progressLogRepository.GetByGoalIdAsync(
            goal.Id,
            Arg.Any<DateTime>(),
            Arg.Any<DateTime>(),
            Arg.Any<CancellationToken>())
            .Returns(progressLogs);

        var selfChecks = new List<SelfCheck>
        {
            SelfCheck.Create(_userId, DateTime.Today, MoodLevel.Good, MotivationLevel.High, EnergyLevel.High, null, _now).Value
        };

        _selfCheckRepository.GetByUserIdAsync(
            _userId,
            Arg.Any<DateTime>(),
            Arg.Any<DateTime>(),
            Arg.Any<CancellationToken>())
            .Returns(selfChecks);

        // Act
        var result = await _service.GetPersonalizedAdviceAsync(_userId, CancellationToken.None);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.ShouldContain("Excellent work");
    }

    [Fact]
    public async Task GetPersonalizedAdviceAsync_Should_ReturnAdvice_WhenUserHasLowCompletionRate()
    {
        // Arrange
        var goal = Goal.Create(_userId, "Test Goal", "Description",
            GoalCategory.Health, GoalFrequency.Daily, DateTime.Today, _now).Value;

        _goalRepository.GetByUserIdAsync(_userId, true, Arg.Any<CancellationToken>())
            .Returns(new List<Goal> { goal });

        var completedValue = ProgressValue.CreateBoolean(true).Value;
        var notCompletedValue = ProgressValue.CreateBoolean(false).Value;
        var progressLogs = new List<ProgressLog>
        {
            ProgressLog.Create(goal.Id, _userId, DateTime.Today, notCompletedValue, null, _now).Value,
            ProgressLog.Create(goal.Id, _userId, DateTime.Today.AddDays(-1), notCompletedValue, null, _now).Value,
            ProgressLog.Create(goal.Id, _userId, DateTime.Today.AddDays(-2), completedValue, null, _now).Value
        };

        _progressLogRepository.GetByGoalIdAsync(
            goal.Id,
            Arg.Any<DateTime>(),
            Arg.Any<DateTime>(),
            Arg.Any<CancellationToken>())
            .Returns(progressLogs);

        _selfCheckRepository.GetByUserIdAsync(
            _userId,
            Arg.Any<DateTime>(),
            Arg.Any<DateTime>(),
            Arg.Any<CancellationToken>())
            .Returns(new List<SelfCheck>());

        // Act
        var result = await _service.GetPersonalizedAdviceAsync(_userId, CancellationToken.None);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.ShouldContain("back on track");
    }

    [Fact]
    public async Task GetPersonalizedAdviceAsync_Should_IncludeMoodInsights_WhenUserHasHighMood()
    {
        // Arrange
        _goalRepository.GetByUserIdAsync(_userId, true, Arg.Any<CancellationToken>())
            .Returns(new List<Goal>());

        _progressLogRepository.GetByGoalIdAsync(
            Arg.Any<Guid>(),
            Arg.Any<DateTime>(),
            Arg.Any<DateTime>(),
            Arg.Any<CancellationToken>())
            .Returns(new List<ProgressLog>());

        var selfChecks = new List<SelfCheck>
        {
            SelfCheck.Create(_userId, DateTime.Today, MoodLevel.Excellent, MotivationLevel.VeryHigh, EnergyLevel.VeryHigh, null, _now).Value,
            SelfCheck.Create(_userId, DateTime.Today.AddDays(-1), MoodLevel.Good, MotivationLevel.High, EnergyLevel.High, null, _now).Value
        };

        _selfCheckRepository.GetByUserIdAsync(
            _userId,
            Arg.Any<DateTime>(),
            Arg.Any<DateTime>(),
            Arg.Any<CancellationToken>())
            .Returns(selfChecks);

        // Act
        var result = await _service.GetPersonalizedAdviceAsync(_userId, CancellationToken.None);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.ShouldContain("mood has been great");
    }

    [Fact]
    public async Task GetPersonalizedAdviceAsync_Should_SuggestCreatingGoal_WhenUserHasNoGoals()
    {
        // Arrange
        _goalRepository.GetByUserIdAsync(_userId, true, Arg.Any<CancellationToken>())
            .Returns(new List<Goal>());

        _progressLogRepository.GetByGoalIdAsync(
            Arg.Any<Guid>(),
            Arg.Any<DateTime>(),
            Arg.Any<DateTime>(),
            Arg.Any<CancellationToken>())
            .Returns(new List<ProgressLog>());

        _selfCheckRepository.GetByUserIdAsync(
            _userId,
            Arg.Any<DateTime>(),
            Arg.Any<DateTime>(),
            Arg.Any<CancellationToken>())
            .Returns(new List<SelfCheck>());

        // Act
        var result = await _service.GetPersonalizedAdviceAsync(_userId, CancellationToken.None);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.ShouldContain("creating your first goal");
    }

    [Fact]
    public async Task GetPersonalizedAdviceAsync_Should_SuggestFocusing_WhenUserHasManyGoals()
    {
        // Arrange
        var goals = new List<Goal>();
        for (int i = 0; i < 6; i++)
        {
            goals.Add(Goal.Create(_userId, $"Goal {i}", "Description",
                GoalCategory.Health, GoalFrequency.Daily, DateTime.Today, _now).Value);
        }

        _goalRepository.GetByUserIdAsync(_userId, true, Arg.Any<CancellationToken>())
            .Returns(goals);

        _progressLogRepository.GetByGoalIdAsync(
            Arg.Any<Guid>(),
            Arg.Any<DateTime>(),
            Arg.Any<DateTime>(),
            Arg.Any<CancellationToken>())
            .Returns(new List<ProgressLog>());

        _selfCheckRepository.GetByUserIdAsync(
            _userId,
            Arg.Any<DateTime>(),
            Arg.Any<DateTime>(),
            Arg.Any<CancellationToken>())
            .Returns(new List<SelfCheck>());

        // Act
        var result = await _service.GetPersonalizedAdviceAsync(_userId, CancellationToken.None);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.ShouldContain("focusing on 2-3 key priorities");
    }
}

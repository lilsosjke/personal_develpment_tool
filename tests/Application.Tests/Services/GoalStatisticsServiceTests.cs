using Application.Abstractions.Data;
using Domain.Goals;
using Infrastructure.Services;
using SharedKernel;

namespace Application.Tests.Services;

public sealed class GoalStatisticsServiceTests
{
    private readonly IProgressLogRepository _progressLogRepository;
    private readonly GoalStatisticsService _service;
    private readonly Guid _goalId = Guid.NewGuid();
    private readonly Guid _userId = Guid.NewGuid();
    private readonly DateTime _now = new(2024, 1, 15, 10, 0, 0, DateTimeKind.Utc);

    public GoalStatisticsServiceTests()
    {
        _progressLogRepository = Substitute.For<IProgressLogRepository>();
        _service = new GoalStatisticsService(_progressLogRepository);
    }

    [Fact]
    public async Task CalculateStatisticsAsync_Should_ReturnZeroStats_WhenNoLogsExist()
    {
        // Arrange
        _progressLogRepository.GetByGoalIdAsync(
            _goalId,
            Arg.Any<DateTime?>(),
            Arg.Any<DateTime?>(),
            Arg.Any<CancellationToken>())
            .Returns(new List<ProgressLog>());

        // Act
        var result = await _service.CalculateStatisticsAsync(_goalId, null, null, CancellationToken.None);

        // Assert
        result.GoalId.ShouldBe(_goalId);
        result.TotalLogs.ShouldBe(0);
        result.CompletedLogs.ShouldBe(0);
        result.CompletionRate.ShouldBe(0.0);
        result.CurrentStreak.ShouldBe(0);
        result.LongestStreak.ShouldBe(0);
        result.LastLogDate.ShouldBeNull();
    }

    [Fact]
    public async Task CalculateStatisticsAsync_Should_CalculateCorrectCompletionRate()
    {
        // Arrange
        var completedValue = ProgressValue.CreateBoolean(true).Value;
        var notCompletedValue = ProgressValue.CreateBoolean(false).Value;

        var progressLogs = new List<ProgressLog>
        {
            ProgressLog.Create(_goalId, _userId, DateTime.Today, completedValue, null, _now).Value,
            ProgressLog.Create(_goalId, _userId, DateTime.Today.AddDays(-1), completedValue, null, _now).Value,
            ProgressLog.Create(_goalId, _userId, DateTime.Today.AddDays(-2), notCompletedValue, null, _now).Value,
            ProgressLog.Create(_goalId, _userId, DateTime.Today.AddDays(-3), completedValue, null, _now).Value
        };

        _progressLogRepository.GetByGoalIdAsync(
            _goalId,
            Arg.Any<DateTime?>(),
            Arg.Any<DateTime?>(),
            Arg.Any<CancellationToken>())
            .Returns(progressLogs);

        // Act
        var result = await _service.CalculateStatisticsAsync(_goalId, null, null, CancellationToken.None);

        // Assert
        result.TotalLogs.ShouldBe(4);
        result.CompletedLogs.ShouldBe(3);
        result.CompletionRate.ShouldBe(0.75);
    }

    [Fact]
    public async Task CalculateStatisticsAsync_Should_CountPercentage100AsCompleted()
    {
        // Arrange
        var percentage100 = ProgressValue.CreatePercentage(100).Value;
        var percentage75 = ProgressValue.CreatePercentage(75).Value;

        var progressLogs = new List<ProgressLog>
        {
            ProgressLog.Create(_goalId, _userId, DateTime.Today, percentage100, null, _now).Value,
            ProgressLog.Create(_goalId, _userId, DateTime.Today.AddDays(-1), percentage75, null, _now).Value
        };

        _progressLogRepository.GetByGoalIdAsync(
            _goalId,
            Arg.Any<DateTime?>(),
            Arg.Any<DateTime?>(),
            Arg.Any<CancellationToken>())
            .Returns(progressLogs);

        // Act
        var result = await _service.CalculateStatisticsAsync(_goalId, null, null, CancellationToken.None);

        // Assert
        result.TotalLogs.ShouldBe(2);
        result.CompletedLogs.ShouldBe(1);
        result.CompletionRate.ShouldBe(0.5);
    }

    [Fact]
    public async Task CalculateStatisticsAsync_Should_CalculateCurrentStreak()
    {
        // Arrange
        var completedValue = ProgressValue.CreateBoolean(true).Value;

        var progressLogs = new List<ProgressLog>
        {
            ProgressLog.Create(_goalId, _userId, DateTime.Today, completedValue, null, _now).Value,
            ProgressLog.Create(_goalId, _userId, DateTime.Today.AddDays(-1), completedValue, null, _now).Value,
            ProgressLog.Create(_goalId, _userId, DateTime.Today.AddDays(-2), completedValue, null, _now).Value
        };

        _progressLogRepository.GetByGoalIdAsync(
            _goalId,
            Arg.Any<DateTime?>(),
            Arg.Any<DateTime?>(),
            Arg.Any<CancellationToken>())
            .Returns(progressLogs);

        // Act
        var result = await _service.CalculateStatisticsAsync(_goalId, null, null, CancellationToken.None);

        // Assert
        result.CurrentStreak.ShouldBe(3);
        result.LongestStreak.ShouldBe(3);
    }

    [Fact]
    public async Task CalculateStatisticsAsync_Should_CalculateLongestStreak()
    {
        // Arrange
        var completedValue = ProgressValue.CreateBoolean(true).Value;
        var notCompletedValue = ProgressValue.CreateBoolean(false).Value;

        var progressLogs = new List<ProgressLog>
        {
            ProgressLog.Create(_goalId, _userId, DateTime.Today.AddDays(-10), completedValue, null, _now).Value,
            ProgressLog.Create(_goalId, _userId, DateTime.Today.AddDays(-11), completedValue, null, _now).Value,
            ProgressLog.Create(_goalId, _userId, DateTime.Today.AddDays(-12), completedValue, null, _now).Value,
            ProgressLog.Create(_goalId, _userId, DateTime.Today.AddDays(-13), completedValue, null, _now).Value,
            ProgressLog.Create(_goalId, _userId, DateTime.Today.AddDays(-15), notCompletedValue, null, _now).Value,
            ProgressLog.Create(_goalId, _userId, DateTime.Today.AddDays(-16), completedValue, null, _now).Value,
            ProgressLog.Create(_goalId, _userId, DateTime.Today.AddDays(-17), completedValue, null, _now).Value
        };

        _progressLogRepository.GetByGoalIdAsync(
            _goalId,
            Arg.Any<DateTime?>(),
            Arg.Any<DateTime?>(),
            Arg.Any<CancellationToken>())
            .Returns(progressLogs);

        // Act
        var result = await _service.CalculateStatisticsAsync(_goalId, null, null, CancellationToken.None);

        // Assert
        result.LongestStreak.ShouldBe(4);
        result.CurrentStreak.ShouldBe(0); // Streak is old, not current
    }

    [Fact]
    public async Task CalculateStatisticsAsync_Should_ReturnLastLogDate()
    {
        // Arrange
        var completedValue = ProgressValue.CreateBoolean(true).Value;

        var progressLogs = new List<ProgressLog>
        {
            ProgressLog.Create(_goalId, _userId, DateTime.Today.AddDays(-5), completedValue, null, _now).Value,
            ProgressLog.Create(_goalId, _userId, DateTime.Today.AddDays(-2), completedValue, null, _now).Value,
            ProgressLog.Create(_goalId, _userId, DateTime.Today.AddDays(-10), completedValue, null, _now).Value
        };

        _progressLogRepository.GetByGoalIdAsync(
            _goalId,
            Arg.Any<DateTime?>(),
            Arg.Any<DateTime?>(),
            Arg.Any<CancellationToken>())
            .Returns(progressLogs);

        // Act
        var result = await _service.CalculateStatisticsAsync(_goalId, null, null, CancellationToken.None);

        // Assert
        result.LastLogDate.ShouldBe(DateTime.Today.AddDays(-2));
    }
}

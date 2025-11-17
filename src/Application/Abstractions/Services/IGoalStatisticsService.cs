using Application.Goals.GetGoalStatistics;

namespace Application.Abstractions.Services;

public interface IGoalStatisticsService
{
    Task<GoalStatisticsResponse> CalculateStatisticsAsync(
        Guid goalId,
        DateTime? startDate,
        DateTime? endDate,
        CancellationToken cancellationToken = default);
}

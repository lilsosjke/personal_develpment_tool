using Application.Abstractions.Messaging;

namespace Application.Goals.GetGoalStatistics;

public sealed record GetGoalStatisticsQuery(
    Guid GoalId,
    DateTime? StartDate = null,
    DateTime? EndDate = null) : IQuery<GoalStatisticsResponse>;

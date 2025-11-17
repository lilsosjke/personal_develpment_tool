using Application.Abstractions.Messaging;

namespace Application.Progress.GetProgressHistory;

public sealed record GetProgressHistoryQuery(
    Guid GoalId,
    DateTime? StartDate = null,
    DateTime? EndDate = null) : IQuery<List<ProgressLogResponse>>;

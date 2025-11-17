using Application.Abstractions.Messaging;

namespace Application.Goals.GetUserGoals;

public sealed record GetUserGoalsQuery(Guid UserId, bool? IsActive = null) : IQuery<List<GoalResponse>>;

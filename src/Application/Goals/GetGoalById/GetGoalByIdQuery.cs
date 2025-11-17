using Application.Abstractions.Messaging;

namespace Application.Goals.GetGoalById;

public sealed record GetGoalByIdQuery(Guid GoalId) : IQuery<GoalResponse>;

using Application.Abstractions.Messaging;

namespace Application.Assessments.GetScoreboard;

public sealed record GetScoreboardQuery(Guid UserId, int WeeksBack = 12) : IQuery<ScoreboardResponse>;
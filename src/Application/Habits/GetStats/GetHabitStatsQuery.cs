using Application.Abstractions.Messaging;

namespace Application.Habits.GetStats;

public sealed record GetHabitStatsQuery(Guid HabitId, Guid UserId) : IQuery<HabitStatsResponse>;
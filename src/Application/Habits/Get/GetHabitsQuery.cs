using Application.Abstractions.Messaging;

namespace Application.Habits.Get;

public sealed record GetHabitsQuery(Guid UserId, bool ActiveOnly = true) : IQuery<List<HabitResponse>>;
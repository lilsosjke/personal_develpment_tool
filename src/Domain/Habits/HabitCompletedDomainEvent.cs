using SharedKernel;

namespace Domain.Habits;

public sealed record HabitCompletedDomainEvent(Guid HabitId, Guid UserId, DateTime CompletedAt) : IDomainEvent;
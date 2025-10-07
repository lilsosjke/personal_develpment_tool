using SharedKernel;

namespace Domain.Habits;

public sealed record HabitDeactivatedDomainEvent(Guid HabitId, Guid UserId) : IDomainEvent;
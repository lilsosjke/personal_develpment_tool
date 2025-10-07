using SharedKernel;

namespace Domain.Habits;

public sealed record HabitUpdatedDomainEvent(Guid HabitId, Guid UserId) : IDomainEvent;
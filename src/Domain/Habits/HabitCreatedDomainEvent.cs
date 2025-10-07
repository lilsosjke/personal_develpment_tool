using SharedKernel;

namespace Domain.Habits;

public sealed record HabitCreatedDomainEvent(Guid HabitId, Guid UserId) : IDomainEvent;
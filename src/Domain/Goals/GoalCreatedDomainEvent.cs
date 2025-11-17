using SharedKernel;

namespace Domain.Goals;

public sealed record GoalCreatedDomainEvent(Guid GoalId, Guid UserId) : IDomainEvent;

using SharedKernel;

namespace Domain.Goals;

public sealed record ProgressLoggedDomainEvent(Guid GoalId, Guid UserId, DateTime LogDate) : IDomainEvent;

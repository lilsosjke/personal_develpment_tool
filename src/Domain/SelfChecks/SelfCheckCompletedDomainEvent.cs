using SharedKernel;

namespace Domain.SelfChecks;

public sealed record SelfCheckCompletedDomainEvent(Guid UserId, DateTime CheckDate) : IDomainEvent;

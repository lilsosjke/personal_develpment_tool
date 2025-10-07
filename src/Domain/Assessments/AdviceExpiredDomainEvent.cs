using SharedKernel;

namespace Domain.Assessments;

public sealed record AdviceExpiredDomainEvent(
    Guid AdviceId,
    Guid AssessmentId) : IDomainEvent;
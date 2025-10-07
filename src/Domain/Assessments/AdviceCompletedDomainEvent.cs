using SharedKernel;

namespace Domain.Assessments;

public sealed record AdviceCompletedDomainEvent(
    Guid AdviceId,
    Guid AssessmentId) : IDomainEvent;
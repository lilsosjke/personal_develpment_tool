using SharedKernel;

namespace Domain.Assessments;

public sealed record AdviceGeneratedDomainEvent(
    Guid AdviceId,
    Guid AssessmentId,
    AdviceType Type,
    AdviceCategory Category) : IDomainEvent;
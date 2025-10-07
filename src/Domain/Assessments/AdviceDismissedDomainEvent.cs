using SharedKernel;

namespace Domain.Assessments;

public sealed record AdviceDismissedDomainEvent(
    Guid AdviceId,
    Guid AssessmentId) : IDomainEvent;
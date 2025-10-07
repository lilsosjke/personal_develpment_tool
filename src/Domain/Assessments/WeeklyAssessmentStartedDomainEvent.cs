using SharedKernel;

namespace Domain.Assessments;

public sealed record WeeklyAssessmentStartedDomainEvent(
    Guid AssessmentId,
    Guid UserId) : IDomainEvent;
using SharedKernel;

namespace Domain.Assessments;

public sealed record WeeklyAssessmentExpiredDomainEvent(
    Guid AssessmentId,
    Guid UserId) : IDomainEvent;
using SharedKernel;

namespace Domain.Assessments;

public sealed record WeeklyAssessmentCreatedDomainEvent(
    Guid AssessmentId,
    Guid UserId,
    DateTime WeekStartDate) : IDomainEvent;
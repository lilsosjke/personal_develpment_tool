using SharedKernel;

namespace Domain.Assessments;

public sealed record WeeklyAssessmentCompletedDomainEvent(
    Guid AssessmentId,
    Guid UserId,
    double MoodScore) : IDomainEvent;
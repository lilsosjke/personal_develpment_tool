using Application.Abstractions.Messaging;

namespace Application.Assessments.GetActive;

public sealed record GetActiveAssessmentQuery(Guid UserId) : IQuery<ActiveAssessmentResponse?>;
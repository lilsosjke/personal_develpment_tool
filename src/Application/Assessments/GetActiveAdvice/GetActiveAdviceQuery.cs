using Application.Abstractions.Messaging;
using Domain.Assessments;

namespace Application.Assessments.GetActiveAdvice;

public sealed record GetActiveAdviceQuery(
    Guid UserId,
    AdviceCategory? Category = null,
    bool IncludeOverdue = true) : IQuery<List<ActiveAdviceResponse>>;
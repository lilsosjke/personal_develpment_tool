using Application.Abstractions.Messaging;
using Application.Common;

namespace Application.Assessments.GetHistory;

public sealed record GetAssessmentHistoryQuery(
    Guid UserId,
    int Page = 1,
    int PageSize = 10) : IQuery<PaginatedResponse<AssessmentHistoryResponse>>;
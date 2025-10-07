using Application.Abstractions.Messaging;
using Application.Common;
using Domain.Assessments;

namespace Application.Assessments.GetAdviceHistory;

public sealed record GetAdviceHistoryQuery(
    Guid UserId,
    AdviceStatus? Status = null,
    AdviceCategory? Category = null,
    int Page = 1,
    int PageSize = 20) : IQuery<PaginatedResponse<AdviceHistoryResponse>>;
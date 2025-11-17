using Application.Abstractions.Messaging;

namespace Application.SelfChecks.GetSelfCheckHistory;

public sealed record GetSelfCheckHistoryQuery(
    Guid UserId, 
    DateTime? StartDate = null, 
    DateTime? EndDate = null) : IQuery<List<SelfCheckResponse>>;

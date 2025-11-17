using Application.Abstractions.Messaging;

namespace Application.SelfChecks.GetLatestSelfCheck;

public sealed record GetLatestSelfCheckQuery(Guid UserId) : IQuery<SelfCheckResponse?>;

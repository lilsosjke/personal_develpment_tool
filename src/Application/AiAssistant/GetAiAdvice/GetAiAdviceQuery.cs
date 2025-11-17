using Application.Abstractions.Messaging;

namespace Application.AiAssistant.GetAiAdvice;

public sealed record GetAiAdviceQuery(Guid UserId) : IQuery<AiAdviceResponse>;

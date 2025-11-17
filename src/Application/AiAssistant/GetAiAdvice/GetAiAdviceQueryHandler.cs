using Application.Abstractions.Authentication;
using Application.Abstractions.Messaging;
using Application.Abstractions.Services;
using Domain.Users;
using SharedKernel;

namespace Application.AiAssistant.GetAiAdvice;

internal sealed class GetAiAdviceQueryHandler(
    IAiAssistantService aiAssistantService,
    IUserContext userContext,
    IDateTimeProvider dateTimeProvider)
    : IQueryHandler<GetAiAdviceQuery, AiAdviceResponse>
{
    public async Task<Result<AiAdviceResponse>> Handle(
        GetAiAdviceQuery query,
        CancellationToken cancellationToken)
    {
        if (query.UserId != userContext.UserId)
        {
            return Result.Failure<AiAdviceResponse>(UserErrors.Unauthorized());
        }

        Result<string> adviceResult = await aiAssistantService.GetPersonalizedAdviceAsync(
            query.UserId,
            cancellationToken);

        if (adviceResult.IsFailure)
        {
            return Result.Failure<AiAdviceResponse>(adviceResult.Error);
        }

        var response = new AiAdviceResponse
        {
            Advice = adviceResult.Value,
            GeneratedAt = dateTimeProvider.UtcNow,
            KeyInsights = ExtractKeyInsights(adviceResult.Value)
        };

        return response;
    }

    private static List<string> ExtractKeyInsights(string advice)
    {
        // Simple extraction: split by newlines and take non-empty lines
        // This can be enhanced based on how the AI service formats its response
        return advice
            .Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(line => line.Length > 10)
            .Take(5)
            .ToList();
    }
}

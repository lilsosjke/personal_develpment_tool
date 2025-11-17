using SharedKernel;

namespace Application.Abstractions.Services;

public interface IAiAssistantService
{
    Task<Result<string>> GetPersonalizedAdviceAsync(
        Guid userId,
        CancellationToken cancellationToken = default);
}

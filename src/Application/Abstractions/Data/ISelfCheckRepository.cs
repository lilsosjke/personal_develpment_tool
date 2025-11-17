using Domain.SelfChecks;

namespace Application.Abstractions.Data;

public interface ISelfCheckRepository
{
    Task<List<SelfCheck>> GetByUserIdAsync(Guid userId, DateTime? startDate, DateTime? endDate, CancellationToken cancellationToken = default);
    Task<SelfCheck?> GetByUserAndDateAsync(Guid userId, DateTime checkDate, CancellationToken cancellationToken = default);
    Task<SelfCheck?> GetLatestByUserIdAsync(Guid userId, CancellationToken cancellationToken = default);
    void Add(SelfCheck selfCheck);
}

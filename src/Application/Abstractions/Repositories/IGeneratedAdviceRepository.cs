using Domain.Assessments;

namespace Application.Abstractions.Repositories;

public interface IGeneratedAdviceRepository
{
    Task<GeneratedAdvice?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<List<GeneratedAdvice>> GetByAssessmentIdAsync(Guid assessmentId, CancellationToken cancellationToken = default);
    Task<List<GeneratedAdvice>> GetActiveByUserIdAsync(Guid userId, AdviceCategory? category = null, CancellationToken cancellationToken = default);
    Task<List<GeneratedAdvice>> GetByUserIdAsync(Guid userId, AdviceStatus? status = null, AdviceCategory? category = null, int skip = 0, int take = 20, CancellationToken cancellationToken = default);
    Task<int> GetCountByUserIdAsync(Guid userId, AdviceStatus? status = null, AdviceCategory? category = null, CancellationToken cancellationToken = default);
    Task<List<GeneratedAdvice>> GetOverdueByUserIdAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<List<GeneratedAdvice>> GetExpiredAdviceAsync(CancellationToken cancellationToken = default);
    Task<int> GetCompletedCountByUserIdAsync(Guid userId, DateTime? fromDate = null, CancellationToken cancellationToken = default);
    Task AddAsync(GeneratedAdvice advice, CancellationToken cancellationToken = default);
    Task AddRangeAsync(IEnumerable<GeneratedAdvice> advice, CancellationToken cancellationToken = default);
    void Update(GeneratedAdvice advice);
    void Delete(GeneratedAdvice advice);
}
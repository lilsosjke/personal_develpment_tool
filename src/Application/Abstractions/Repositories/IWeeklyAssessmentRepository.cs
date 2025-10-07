using Domain.Assessments;

namespace Application.Abstractions.Repositories;

public interface IWeeklyAssessmentRepository
{
    Task<WeeklyAssessment?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<WeeklyAssessment?> GetByUserAndWeekAsync(Guid userId, DateTime weekStartDate, CancellationToken cancellationToken = default);
    Task<WeeklyAssessment?> GetActiveByUserIdAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<List<WeeklyAssessment>> GetByUserIdAsync(Guid userId, int skip = 0, int take = 10, CancellationToken cancellationToken = default);
    Task<List<WeeklyAssessment>> GetCompletedByUserIdAsync(Guid userId, DateTime? fromDate = null, CancellationToken cancellationToken = default);
    Task<int> GetCountByUserIdAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<List<WeeklyAssessment>> GetExpiredAssessmentsAsync(CancellationToken cancellationToken = default);
    Task AddAsync(WeeklyAssessment assessment, CancellationToken cancellationToken = default);
    void Update(WeeklyAssessment assessment);
    void Delete(WeeklyAssessment assessment);
}
using Domain.Assessments;

namespace Application.Abstractions.Repositories;

public interface IAssessmentAnalysisRepository
{
    Task<AssessmentAnalysis?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<AssessmentAnalysis?> GetByAssessmentIdAsync(Guid assessmentId, CancellationToken cancellationToken = default);
    Task<List<AssessmentAnalysis>> GetByUserIdAsync(Guid userId, DateTime? fromDate = null, CancellationToken cancellationToken = default);
    Task<List<AssessmentAnalysis>> GetRecentByUserIdAsync(Guid userId, int count = 10, CancellationToken cancellationToken = default);
    Task<double> GetAverageMoodScoreByUserIdAsync(Guid userId, DateTime? fromDate = null, CancellationToken cancellationToken = default);
    Task<List<string>> GetTopThemesByUserIdAsync(Guid userId, int count = 10, DateTime? fromDate = null, CancellationToken cancellationToken = default);
    Task AddAsync(AssessmentAnalysis analysis, CancellationToken cancellationToken = default);
    void Update(AssessmentAnalysis analysis);
    void Delete(AssessmentAnalysis analysis);
}
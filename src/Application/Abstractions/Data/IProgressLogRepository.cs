using Domain.Goals;

namespace Application.Abstractions.Data;

public interface IProgressLogRepository
{
    Task<List<ProgressLog>> GetByGoalIdAsync(Guid goalId, DateTime? startDate, DateTime? endDate, CancellationToken cancellationToken = default);
    Task<ProgressLog?> GetByGoalAndDateAsync(Guid goalId, DateTime logDate, CancellationToken cancellationToken = default);
    void Add(ProgressLog progressLog);
}

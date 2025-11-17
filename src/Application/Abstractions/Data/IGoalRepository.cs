using Domain.Goals;

namespace Application.Abstractions.Data;

public interface IGoalRepository
{
    Task<Goal?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<List<Goal>> GetByUserIdAsync(Guid userId, bool? isActive = null, CancellationToken cancellationToken = default);
    void Add(Goal goal);
    void Update(Goal goal);
    void Delete(Goal goal);
}

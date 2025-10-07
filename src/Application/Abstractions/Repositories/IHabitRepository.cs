using Domain.Habits;

namespace Application.Abstractions.Repositories;

public interface IHabitRepository
{
    Task<Habit?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<List<Habit>> GetByUserIdAsync(Guid userId, CancellationToken cancellationToken = default);
    Task AddAsync(Habit habit, CancellationToken cancellationToken = default);
    void Update(Habit habit);
    void Delete(Habit habit);
}
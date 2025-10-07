using Domain.Habits;

namespace Application.Abstractions.Repositories;

public interface IHabitEntryRepository
{
    Task<List<HabitEntry>> GetByHabitIdAsync(Guid habitId, DateTime? fromDate = null, CancellationToken cancellationToken = default);
    Task<HabitEntry?> GetTodaysEntryAsync(Guid habitId, Guid userId, CancellationToken cancellationToken = default);
    Task AddAsync(HabitEntry entry, CancellationToken cancellationToken = default);
}
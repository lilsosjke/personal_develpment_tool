using Application.Abstractions.Repositories;
using Domain.Habits;
using Infrastructure.Database;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Infrastructure.Repositories;

internal sealed class HabitRepository(ApplicationDbContext context, ILogger<HabitRepository> logger)
    : IHabitRepository
{
    public async Task<Habit?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        try
        {
            return await context.Habits
                .SingleOrDefaultAsync(h => h.Id == id, cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error retrieving habit with ID {HabitId}", id);
            throw;
        }
    }

    public async Task<List<Habit>> GetByUserIdAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        try
        {
            return await context.Habits
                .Where(h => h.UserId == userId)
                .OrderBy(h => h.Name)
                .ToListAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error retrieving habits for user {UserId}", userId);
            throw;
        }
    }

    public async Task AddAsync(Habit habit, CancellationToken cancellationToken = default)
    {
        try
        {
            await context.Habits.AddAsync(habit, cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error adding habit with ID {HabitId}", habit.Id);
            throw;
        }
    }

    public void Update(Habit habit)
    {
        try
        {
            context.Habits.Update(habit);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error updating habit with ID {HabitId}", habit.Id);
            throw;
        }
    }

    public void Delete(Habit habit)
    {
        try
        {
            context.Habits.Remove(habit);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error deleting habit with ID {HabitId}", habit.Id);
            throw;
        }
    }
}
using Application.Abstractions.Repositories;
using Domain.Habits;
using Infrastructure.Database;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Infrastructure.Repositories;

internal sealed class HabitEntryRepository(ApplicationDbContext context, ILogger<HabitEntryRepository> logger)
    : IHabitEntryRepository
{
    public async Task<List<HabitEntry>> GetByHabitIdAsync(Guid habitId, DateTime? fromDate = null, CancellationToken cancellationToken = default)
    {
        try
        {
            var query = context.HabitEntries
                .Where(he => he.HabitId == habitId);

            if (fromDate.HasValue)
            {
                query = query.Where(he => he.CompletedAt >= fromDate.Value);
            }

            return await query
                .OrderBy(he => he.CompletedAt)
                .ToListAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error retrieving habit entries for habit {HabitId} from date {FromDate}",
                habitId, fromDate);
            throw;
        }
    }

    public async Task<HabitEntry?> GetTodaysEntryAsync(Guid habitId, Guid userId, CancellationToken cancellationToken = default)
    {
        try
        {
            var today = DateTime.UtcNow.Date;

            return await context.HabitEntries
                .SingleOrDefaultAsync(he =>
                    he.HabitId == habitId &&
                    he.UserId == userId &&
                    he.CompletedAt.Date == today, cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error retrieving today's entry for habit {HabitId} and user {UserId}",
                habitId, userId);
            throw;
        }
    }

    public async Task AddAsync(HabitEntry entry, CancellationToken cancellationToken = default)
    {
        try
        {
            await context.HabitEntries.AddAsync(entry, cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error adding habit entry with ID {EntryId} for habit {HabitId}",
                entry.Id, entry.HabitId);
            throw;
        }
    }
}
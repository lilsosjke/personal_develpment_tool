using Application.Abstractions.Data;
using Domain.Goals;
using Infrastructure.Database;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Goals;

internal sealed class ProgressLogRepository(ApplicationDbContext context) : IProgressLogRepository
{
    public async Task<List<ProgressLog>> GetByGoalIdAsync(
        Guid goalId,
        DateTime? startDate,
        DateTime? endDate,
        CancellationToken cancellationToken = default)
    {
        IQueryable<ProgressLog> query = context.ProgressLogs
            .Where(p => p.GoalId == goalId);

        if (startDate.HasValue)
        {
            query = query.Where(p => p.LogDate >= startDate.Value);
        }

        if (endDate.HasValue)
        {
            query = query.Where(p => p.LogDate <= endDate.Value);
        }

        return await query
            .OrderByDescending(p => p.LogDate)
            .ToListAsync(cancellationToken);
    }

    public async Task<ProgressLog?> GetByGoalAndDateAsync(
        Guid goalId,
        DateTime logDate,
        CancellationToken cancellationToken = default)
    {
        return await context.ProgressLogs
            .FirstOrDefaultAsync(
                p => p.GoalId == goalId && p.LogDate.Date == logDate.Date,
                cancellationToken);
    }

    public void Add(ProgressLog progressLog)
    {
        context.ProgressLogs.Add(progressLog);
    }
}

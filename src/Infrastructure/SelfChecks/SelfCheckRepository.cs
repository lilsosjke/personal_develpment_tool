using Application.Abstractions.Data;
using Domain.SelfChecks;
using Infrastructure.Database;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.SelfChecks;

internal sealed class SelfCheckRepository(ApplicationDbContext context) : ISelfCheckRepository
{
    public async Task<List<SelfCheck>> GetByUserIdAsync(
        Guid userId,
        DateTime? startDate,
        DateTime? endDate,
        CancellationToken cancellationToken = default)
    {
        IQueryable<SelfCheck> query = context.SelfChecks
            .Where(s => s.UserId == userId);

        if (startDate.HasValue)
        {
            query = query.Where(s => s.CheckDate >= startDate.Value.Date);
        }

        if (endDate.HasValue)
        {
            query = query.Where(s => s.CheckDate <= endDate.Value.Date);
        }

        return await query
            .OrderByDescending(s => s.CheckDate)
            .ToListAsync(cancellationToken);
    }

    public async Task<SelfCheck?> GetByUserAndDateAsync(
        Guid userId,
        DateTime checkDate,
        CancellationToken cancellationToken = default)
    {
        return await context.SelfChecks
            .FirstOrDefaultAsync(
                s => s.UserId == userId && s.CheckDate.Date == checkDate.Date,
                cancellationToken);
    }

    public async Task<SelfCheck?> GetLatestByUserIdAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        return await context.SelfChecks
            .Where(s => s.UserId == userId)
            .OrderByDescending(s => s.CheckDate)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public void Add(SelfCheck selfCheck)
    {
        context.SelfChecks.Add(selfCheck);
    }
}

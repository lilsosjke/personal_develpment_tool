using Application.Abstractions.Data;
using Domain.Goals;
using Infrastructure.Database;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Goals;

internal sealed class GoalRepository(ApplicationDbContext context) : IGoalRepository
{
    public async Task<Goal?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await context.Goals
            .Include(g => g.ProgressLogs)
            .FirstOrDefaultAsync(g => g.Id == id, cancellationToken);
    }

    public async Task<List<Goal>> GetByUserIdAsync(
        Guid userId,
        bool? isActive = null,
        CancellationToken cancellationToken = default)
    {
        IQueryable<Goal> query = context.Goals
            .Where(g => g.UserId == userId);

        if (isActive.HasValue)
        {
            query = query.Where(g => g.IsActive == isActive.Value);
        }

        return await query
            .OrderByDescending(g => g.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    public void Add(Goal goal)
    {
        context.Goals.Add(goal);
    }

    public void Update(Goal goal)
    {
        context.Goals.Update(goal);
    }

    public void Delete(Goal goal)
    {
        context.Goals.Remove(goal);
    }
}

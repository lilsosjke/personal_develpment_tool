using Application.Abstractions.Repositories;
using Domain.Assessments;
using Infrastructure.Database;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Infrastructure.Repositories;

internal sealed class GeneratedAdviceRepository(ApplicationDbContext context, ILogger<GeneratedAdviceRepository> logger)
    : IGeneratedAdviceRepository
{
    public async Task<GeneratedAdvice?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        try
        {
            return await context.GeneratedAdvice
                .Include(a => a.Assessment)
                .SingleOrDefaultAsync(a => a.Id == id, cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error retrieving generated advice with ID {AdviceId}", id);
            throw;
        }
    }

    public async Task<List<GeneratedAdvice>> GetByAssessmentIdAsync(Guid assessmentId, CancellationToken cancellationToken = default)
    {
        try
        {
            return await context.GeneratedAdvice
                .Where(a => a.AssessmentId == assessmentId)
                .OrderByDescending(a => a.GeneratedAt)
                .ToListAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error retrieving generated advice for assessment {AssessmentId}", assessmentId);
            throw;
        }
    }

    public async Task<List<GeneratedAdvice>> GetActiveByUserIdAsync(Guid userId, AdviceCategory? category = null, CancellationToken cancellationToken = default)
    {
        try
        {
            var query = context.GeneratedAdvice
                .Include(a => a.Assessment)
                .Where(a => a.Assessment.UserId == userId && a.Status == AdviceStatus.Active);

            if (category.HasValue)
            {
                query = query.Where(a => a.Category == category.Value);
            }

            return await query
                .OrderBy(a => a.TaskDueDate ?? DateTime.MaxValue)
                .ThenByDescending(a => a.GeneratedAt)
                .ToListAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error retrieving active advice for user {UserId}", userId);
            throw;
        }
    }

    public async Task<List<GeneratedAdvice>> GetByUserIdAsync(Guid userId, AdviceStatus? status = null, AdviceCategory? category = null, int skip = 0, int take = 20, CancellationToken cancellationToken = default)
    {
        try
        {
            var query = context.GeneratedAdvice
                .Include(a => a.Assessment)
                .Where(a => a.Assessment.UserId == userId);

            if (status.HasValue)
            {
                query = query.Where(a => a.Status == status.Value);
            }

            if (category.HasValue)
            {
                query = query.Where(a => a.Category == category.Value);
            }

            return await query
                .OrderByDescending(a => a.GeneratedAt)
                .Skip(skip)
                .Take(take)
                .ToListAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error retrieving advice for user {UserId}", userId);
            throw;
        }
    }

    public async Task<int> GetCountByUserIdAsync(Guid userId, AdviceStatus? status = null, AdviceCategory? category = null, CancellationToken cancellationToken = default)
    {
        try
        {
            var query = context.GeneratedAdvice
                .Include(a => a.Assessment)
                .Where(a => a.Assessment.UserId == userId);

            if (status.HasValue)
            {
                query = query.Where(a => a.Status == status.Value);
            }

            if (category.HasValue)
            {
                query = query.Where(a => a.Category == category.Value);
            }

            return await query.CountAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error counting advice for user {UserId}", userId);
            throw;
        }
    }

    public async Task<List<GeneratedAdvice>> GetOverdueByUserIdAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        try
        {
            var now = DateTime.UtcNow;

            return await context.GeneratedAdvice
                .Include(a => a.Assessment)
                .Where(a => a.Assessment.UserId == userId &&
                           a.Status == AdviceStatus.Active &&
                           a.TaskDueDate.HasValue &&
                           a.TaskDueDate.Value < now)
                .OrderBy(a => a.TaskDueDate)
                .ToListAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error retrieving overdue advice for user {UserId}", userId);
            throw;
        }
    }

    public async Task<List<GeneratedAdvice>> GetExpiredAdviceAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var now = DateTime.UtcNow;

            return await context.GeneratedAdvice
                .Where(a => a.Status == AdviceStatus.Active &&
                           a.TaskDueDate.HasValue &&
                           a.TaskDueDate.Value < now)
                .ToListAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error retrieving expired advice");
            throw;
        }
    }

    public async Task<int> GetCompletedCountByUserIdAsync(Guid userId, DateTime? fromDate = null, CancellationToken cancellationToken = default)
    {
        try
        {
            var query = context.GeneratedAdvice
                .Include(a => a.Assessment)
                .Where(a => a.Assessment.UserId == userId && a.Status == AdviceStatus.Completed);

            if (fromDate.HasValue)
            {
                query = query.Where(a => a.CompletedAt >= fromDate.Value);
            }

            return await query.CountAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error counting completed advice for user {UserId}", userId);
            throw;
        }
    }

    public async Task AddAsync(GeneratedAdvice advice, CancellationToken cancellationToken = default)
    {
        try
        {
            await context.GeneratedAdvice.AddAsync(advice, cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error adding generated advice with ID {AdviceId}", advice.Id);
            throw;
        }
    }

    public async Task AddRangeAsync(IEnumerable<GeneratedAdvice> advice, CancellationToken cancellationToken = default)
    {
        try
        {
            await context.GeneratedAdvice.AddRangeAsync(advice, cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error adding multiple generated advice items");
            throw;
        }
    }

    public void Update(GeneratedAdvice advice)
    {
        try
        {
            context.GeneratedAdvice.Update(advice);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error updating generated advice with ID {AdviceId}", advice.Id);
            throw;
        }
    }

    public void Delete(GeneratedAdvice advice)
    {
        try
        {
            context.GeneratedAdvice.Remove(advice);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error deleting generated advice with ID {AdviceId}", advice.Id);
            throw;
        }
    }
}
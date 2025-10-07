using Application.Abstractions.Repositories;
using Domain.Assessments;
using Infrastructure.Database;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Infrastructure.Repositories;

internal sealed class WeeklyAssessmentRepository(ApplicationDbContext context, ILogger<WeeklyAssessmentRepository> logger)
    : IWeeklyAssessmentRepository
{
    public async Task<WeeklyAssessment?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        try
        {
            return await context.WeeklyAssessments
                .Include(a => a.Messages)
                .Include(a => a.Analysis)
                .Include(a => a.Advice)
                .SingleOrDefaultAsync(a => a.Id == id, cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error retrieving assessment with ID {AssessmentId}", id);
            throw;
        }
    }

    public async Task<WeeklyAssessment?> GetByUserAndWeekAsync(Guid userId, DateTime weekStartDate, CancellationToken cancellationToken = default)
    {
        try
        {
            return await context.WeeklyAssessments
                .Include(a => a.Messages)
                .Include(a => a.Analysis)
                .Include(a => a.Advice)
                .SingleOrDefaultAsync(a => a.UserId == userId && a.WeekStartDate.Date == weekStartDate.Date, cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error retrieving assessment for user {UserId} and week {WeekStartDate}", userId, weekStartDate);
            throw;
        }
    }

    public async Task<WeeklyAssessment?> GetActiveByUserIdAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        try
        {
            return await context.WeeklyAssessments
                .Include(a => a.Messages)
                .Where(a => a.UserId == userId && a.Status == AssessmentStatus.InProgress)
                .OrderByDescending(a => a.CreatedAt)
                .FirstOrDefaultAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error retrieving active assessment for user {UserId}", userId);
            throw;
        }
    }

    public async Task<List<WeeklyAssessment>> GetByUserIdAsync(Guid userId, int skip = 0, int take = 10, CancellationToken cancellationToken = default)
    {
        try
        {
            return await context.WeeklyAssessments
                .Include(a => a.Analysis)
                .Include(a => a.Advice)
                .Where(a => a.UserId == userId)
                .OrderByDescending(a => a.WeekStartDate)
                .Skip(skip)
                .Take(take)
                .ToListAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error retrieving assessments for user {UserId}", userId);
            throw;
        }
    }

    public async Task<List<WeeklyAssessment>> GetCompletedByUserIdAsync(Guid userId, DateTime? fromDate = null, CancellationToken cancellationToken = default)
    {
        try
        {
            var query = context.WeeklyAssessments
                .Include(a => a.Analysis)
                .Where(a => a.UserId == userId && a.Status == AssessmentStatus.Completed);

            if (fromDate.HasValue)
            {
                query = query.Where(a => a.WeekStartDate >= fromDate.Value);
            }

            return await query
                .OrderBy(a => a.WeekStartDate)
                .ToListAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error retrieving completed assessments for user {UserId}", userId);
            throw;
        }
    }

    public async Task<int> GetCountByUserIdAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        try
        {
            return await context.WeeklyAssessments
                .CountAsync(a => a.UserId == userId, cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error counting assessments for user {UserId}", userId);
            throw;
        }
    }

    public async Task<List<WeeklyAssessment>> GetExpiredAssessmentsAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var cutoffDate = DateTime.UtcNow.Date.AddDays(-14); // 2 weeks old

            return await context.WeeklyAssessments
                .Where(a => a.Status == AssessmentStatus.InProgress && a.WeekStartDate < cutoffDate)
                .ToListAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error retrieving expired assessments");
            throw;
        }
    }

    public async Task AddAsync(WeeklyAssessment assessment, CancellationToken cancellationToken = default)
    {
        try
        {
            await context.WeeklyAssessments.AddAsync(assessment, cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error adding assessment with ID {AssessmentId}", assessment.Id);
            throw;
        }
    }

    public void Update(WeeklyAssessment assessment)
    {
        try
        {
            context.WeeklyAssessments.Update(assessment);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error updating assessment with ID {AssessmentId}", assessment.Id);
            throw;
        }
    }

    public void Delete(WeeklyAssessment assessment)
    {
        try
        {
            context.WeeklyAssessments.Remove(assessment);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error deleting assessment with ID {AssessmentId}", assessment.Id);
            throw;
        }
    }
}
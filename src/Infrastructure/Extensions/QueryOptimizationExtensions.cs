using Domain.Assessments;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Extensions;

public static class QueryOptimizationExtensions
{
    /// <summary>
    /// Optimized query for assessment scoreboard with proper indexing
    /// </summary>
    public static IQueryable<WeeklyAssessment> ForScoreboard(this IQueryable<WeeklyAssessment> query, Guid userId)
    {
        return query
            .Where(a => a.UserId == userId && a.Status == AssessmentStatus.Completed)
            .Include(a => a.Analysis)
            .OrderByDescending(a => a.WeekStartDate)
            .AsNoTracking();
    }

    /// <summary>
    /// Optimized query for assessment history with pagination
    /// </summary>
    public static IQueryable<WeeklyAssessment> ForHistory(this IQueryable<WeeklyAssessment> query, Guid userId, int skip, int take)
    {
        return query
            .Where(a => a.UserId == userId)
            .Include(a => a.Analysis)
            .OrderByDescending(a => a.WeekStartDate)
            .Skip(skip)
            .Take(take)
            .AsNoTracking();
    }

    /// <summary>
    /// Optimized query for active assessments
    /// </summary>
    public static IQueryable<WeeklyAssessment> ForActiveAssessment(this IQueryable<WeeklyAssessment> query, Guid userId)
    {
        return query
            .Where(a => a.UserId == userId && a.Status == AssessmentStatus.InProgress)
            .Include(a => a.Messages.OrderBy(m => m.SequenceNumber))
            .OrderByDescending(a => a.CreatedAt)
            .AsNoTracking();
    }

    /// <summary>
    /// Optimized query for active advice
    /// </summary>
    public static IQueryable<GeneratedAdvice> ForActiveAdvice(this IQueryable<GeneratedAdvice> query, Guid userId)
    {
        return query
            .Where(a => a.Assessment.UserId == userId &&
                       (a.Status == AdviceStatus.Pending || a.Status == AdviceStatus.InProgress))
            .Include(a => a.Assessment)
            .OrderByDescending(a => a.CreatedAt)
            .AsNoTracking();
    }

    /// <summary>
    /// Optimized query for advice history with filtering
    /// </summary>
    public static IQueryable<GeneratedAdvice> ForAdviceHistory(
        this IQueryable<GeneratedAdvice> query,
        Guid userId,
        AdviceStatus? status = null,
        AdviceCategory? category = null,
        int skip = 0,
        int take = 20)
    {
        var filteredQuery = query.Where(a => a.Assessment.UserId == userId);

        if (status.HasValue)
        {
            filteredQuery = filteredQuery.Where(a => a.Status == status.Value);
        }

        if (category.HasValue)
        {
            filteredQuery = filteredQuery.Where(a => a.Category == category.Value);
        }

        return filteredQuery
            .Include(a => a.Assessment)
            .OrderByDescending(a => a.CreatedAt)
            .Skip(skip)
            .Take(take)
            .AsNoTracking();
    }

    /// <summary>
    /// Optimized query for trend analysis
    /// </summary>
    public static IQueryable<WeeklyAssessment> ForTrendAnalysis(this IQueryable<WeeklyAssessment> query, Guid userId, DateTime fromDate)
    {
        return query
            .Where(a => a.UserId == userId &&
                       a.Status == AssessmentStatus.Completed &&
                       a.WeekStartDate >= fromDate)
            .Include(a => a.Analysis)
            .OrderBy(a => a.WeekStartDate)
            .AsNoTracking();
    }

    /// <summary>
    /// Optimized query for assessment statistics
    /// </summary>
    public static IQueryable<AssessmentAnalysis> ForStatistics(this IQueryable<AssessmentAnalysis> query, Guid userId)
    {
        return query
            .Where(a => a.Assessment.UserId == userId)
            .Select(a => new AssessmentAnalysis
            {
                Id = a.Id,
                AssessmentId = a.AssessmentId,
                MoodScore = a.MoodScore,
                ConfidenceLevel = a.ConfidenceLevel,
                CreatedAt = a.CreatedAt,
                Assessment = new WeeklyAssessment
                {
                    Id = a.Assessment.Id,
                    WeekStartDate = a.Assessment.WeekStartDate,
                    Status = a.Assessment.Status
                }
            })
            .AsNoTracking();
    }

    /// <summary>
    /// Batch load assessments with related data
    /// </summary>
    public static IQueryable<WeeklyAssessment> WithFullData(this IQueryable<WeeklyAssessment> query)
    {
        return query
            .Include(a => a.Messages)
            .Include(a => a.Analysis)
            .Include(a => a.GeneratedAdvice)
            .AsSplitQuery(); // Use split queries for better performance with multiple includes
    }

    /// <summary>
    /// Optimized count query for pagination
    /// </summary>
    public static async Task<int> CountForUserAsync(this IQueryable<WeeklyAssessment> query, Guid userId, CancellationToken cancellationToken = default)
    {
        return await query
            .Where(a => a.UserId == userId)
            .CountAsync(cancellationToken);
    }

    /// <summary>
    /// Optimized count query for advice pagination
    /// </summary>
    public static async Task<int> CountAdviceForUserAsync(
        this IQueryable<GeneratedAdvice> query,
        Guid userId,
        AdviceStatus? status = null,
        AdviceCategory? category = null,
        CancellationToken cancellationToken = default)
    {
        var filteredQuery = query.Where(a => a.Assessment.UserId == userId);

        if (status.HasValue)
        {
            filteredQuery = filteredQuery.Where(a => a.Status == status.Value);
        }

        if (category.HasValue)
        {
            filteredQuery = filteredQuery.Where(a => a.Category == category.Value);
        }

        return await filteredQuery.CountAsync(cancellationToken);
    }
}
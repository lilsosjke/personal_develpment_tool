using Application.Abstractions.Repositories;
using Domain.Assessments;
using Infrastructure.Database;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Infrastructure.Repositories;

internal sealed class AssessmentAnalysisRepository(ApplicationDbContext context, ILogger<AssessmentAnalysisRepository> logger)
    : IAssessmentAnalysisRepository
{
    public async Task<AssessmentAnalysis?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        try
        {
            return await context.AssessmentAnalyses
                .SingleOrDefaultAsync(a => a.Id == id, cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error retrieving assessment analysis with ID {AnalysisId}", id);
            throw;
        }
    }

    public async Task<AssessmentAnalysis?> GetByAssessmentIdAsync(Guid assessmentId, CancellationToken cancellationToken = default)
    {
        try
        {
            return await context.AssessmentAnalyses
                .SingleOrDefaultAsync(a => a.AssessmentId == assessmentId, cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error retrieving assessment analysis for assessment {AssessmentId}", assessmentId);
            throw;
        }
    }

    public async Task<List<AssessmentAnalysis>> GetByUserIdAsync(Guid userId, DateTime? fromDate = null, CancellationToken cancellationToken = default)
    {
        try
        {
            var query = context.AssessmentAnalyses
                .Include(a => a.Assessment)
                .Where(a => a.Assessment.UserId == userId);

            if (fromDate.HasValue)
            {
                query = query.Where(a => a.Assessment.WeekStartDate >= fromDate.Value);
            }

            return await query
                .OrderBy(a => a.Assessment.WeekStartDate)
                .ToListAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error retrieving assessment analyses for user {UserId}", userId);
            throw;
        }
    }

    public async Task<List<AssessmentAnalysis>> GetRecentByUserIdAsync(Guid userId, int count = 10, CancellationToken cancellationToken = default)
    {
        try
        {
            return await context.AssessmentAnalyses
                .Include(a => a.Assessment)
                .Where(a => a.Assessment.UserId == userId)
                .OrderByDescending(a => a.Assessment.WeekStartDate)
                .Take(count)
                .ToListAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error retrieving recent assessment analyses for user {UserId}", userId);
            throw;
        }
    }

    public async Task<double> GetAverageMoodScoreByUserIdAsync(Guid userId, DateTime? fromDate = null, CancellationToken cancellationToken = default)
    {
        try
        {
            var query = context.AssessmentAnalyses
                .Include(a => a.Assessment)
                .Where(a => a.Assessment.UserId == userId);

            if (fromDate.HasValue)
            {
                query = query.Where(a => a.Assessment.WeekStartDate >= fromDate.Value);
            }

            var analyses = await query.ToListAsync(cancellationToken);
            return analyses.Any() ? analyses.Average(a => a.MoodScore) : 0;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error calculating average mood score for user {UserId}", userId);
            throw;
        }
    }

    public async Task<List<string>> GetTopThemesByUserIdAsync(Guid userId, int count = 10, DateTime? fromDate = null, CancellationToken cancellationToken = default)
    {
        try
        {
            var query = context.AssessmentAnalyses
                .Include(a => a.Assessment)
                .Where(a => a.Assessment.UserId == userId);

            if (fromDate.HasValue)
            {
                query = query.Where(a => a.Assessment.WeekStartDate >= fromDate.Value);
            }

            var analyses = await query.ToListAsync(cancellationToken);

            var allThemes = analyses.SelectMany(a => a.ExtractedThemes);

            return allThemes
                .GroupBy(theme => theme)
                .OrderByDescending(g => g.Count())
                .Take(count)
                .Select(g => g.Key)
                .ToList();
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error retrieving top themes for user {UserId}", userId);
            throw;
        }
    }

    public async Task AddAsync(AssessmentAnalysis analysis, CancellationToken cancellationToken = default)
    {
        try
        {
            await context.AssessmentAnalyses.AddAsync(analysis, cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error adding assessment analysis with ID {AnalysisId}", analysis.Id);
            throw;
        }
    }

    public void Update(AssessmentAnalysis analysis)
    {
        try
        {
            context.AssessmentAnalyses.Update(analysis);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error updating assessment analysis with ID {AnalysisId}", analysis.Id);
            throw;
        }
    }

    public void Delete(AssessmentAnalysis analysis)
    {
        try
        {
            context.AssessmentAnalyses.Remove(analysis);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error deleting assessment analysis with ID {AnalysisId}", analysis.Id);
            throw;
        }
    }
}
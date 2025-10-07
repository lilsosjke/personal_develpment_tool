using Application.Abstractions.Data;
using Domain.Assessments;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Infrastructure.Services;

/// <summary>
/// Service that enhances existing analytics with assessment data
/// </summary>
internal sealed class AssessmentAnalyticsEnhancer(
    IApplicationDbContext context,
    ILogger<AssessmentAnalyticsEnhancer> logger)
{
    public async Task<Dictionary<string, object>> GetEnhancedMetricsAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        try
        {
            var metrics = new Dictionary<string, object>();

            // Assessment completion metrics
            var assessmentMetrics = await GetAssessmentMetricsAsync(userId, cancellationToken);
            metrics.Add("assessments", assessmentMetrics);

            // Mood analytics
            var moodMetrics = await GetMoodAnalyticsAsync(userId, cancellationToken);
            metrics.Add("mood", moodMetrics);

            // Advice effectiveness
            var adviceMetrics = await GetAdviceEffectivenessAsync(userId, cancellationToken);
            metrics.Add("advice", adviceMetrics);

            // Theme evolution
            var themeMetrics = await GetThemeEvolutionAsync(userId, cancellationToken);
            metrics.Add("themes", themeMetrics);

            return metrics;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error getting enhanced metrics for user {UserId}", userId);
            throw;
        }
    }

    private async Task<object> GetAssessmentMetricsAsync(Guid userId, CancellationToken cancellationToken)
    {
        var assessments = await context.WeeklyAssessments
            .Where(a => a.UserId == userId)
            .ToListAsync(cancellationToken);

        var completed = assessments.Count(a => a.Status == AssessmentStatus.Completed);
        var inProgress = assessments.Count(a => a.Status == AssessmentStatus.InProgress);
        var expired = assessments.Count(a => a.Status == AssessmentStatus.Expired);

        return new
        {
            Total = assessments.Count,
            Completed = completed,
            InProgress = inProgress,
            Expired = expired,
            CompletionRate = assessments.Count > 0 ? (double)completed / assessments.Count * 100 : 0,
            AverageTimeToComplete = await CalculateAverageCompletionTimeAsync(userId, cancellationToken)
        };
    }

    private async Task<object> GetMoodAnalyticsAsync(Guid userId, CancellationToken cancellationToken)
    {
        var analyses = await context.AssessmentAnalyses
            .Include(a => a.Assessment)
            .Where(a => a.Assessment.UserId == userId)
            .OrderBy(a => a.AnalyzedAt)
            .ToListAsync(cancellationToken);

        if (!analyses.Any())
        {
            return new { Message = "No mood data available" };
        }

        var moodScores = analyses.Select(a => a.MoodScore).ToList();
        var averageMood = moodScores.Average();
        var moodVariability = CalculateStandardDeviation(moodScores);

        // Mood distribution
        var moodDistribution = new
        {
            Low = moodScores.Count(m => m <= 3),
            Medium = moodScores.Count(m => m > 3 && m <= 7),
            High = moodScores.Count(m => m > 7)
        };

        return new
        {
            Average = Math.Round(averageMood, 1),
            Variability = Math.Round(moodVariability, 2),
            Distribution = moodDistribution,
            Trend = CalculateMoodTrend(moodScores),
            BestWeek = analyses.OrderByDescending(a => a.MoodScore).First().Assessment.WeekStartDate,
            WorstWeek = analyses.OrderBy(a => a.MoodScore).First().Assessment.WeekStartDate
        };
    }

    private async Task<object> GetAdviceEffectivenessAsync(Guid userId, CancellationToken cancellationToken)
    {
        var advice = await context.GeneratedAdvice
            .Include(a => a.Assessment)
            .Where(a => a.Assessment.UserId == userId)
            .ToListAsync(cancellationToken);

        if (!advice.Any())
        {
            return new { Message = "No advice data available" };
        }

        var byCategory = advice
            .GroupBy(a => a.Category)
            .ToDictionary(g => g.Key.ToString(), g => new
            {
                Total = g.Count(),
                Completed = g.Count(a => a.Status == AdviceStatus.Completed),
                CompletionRate = g.Count() > 0 ? (double)g.Count(a => a.Status == AdviceStatus.Completed) / g.Count() * 100 : 0
            });

        var byType = advice
            .GroupBy(a => a.Type)
            .ToDictionary(g => g.Key.ToString(), g => new
            {
                Total = g.Count(),
                Completed = g.Count(a => a.Status == AdviceStatus.Completed),
                CompletionRate = g.Count() > 0 ? (double)g.Count(a => a.Status == AdviceStatus.Completed) / g.Count() * 100 : 0
            });

        return new
        {
            Overall = new
            {
                Total = advice.Count,
                Completed = advice.Count(a => a.Status == AdviceStatus.Completed),
                CompletionRate = advice.Count > 0 ? (double)advice.Count(a => a.Status == AdviceStatus.Completed) / advice.Count * 100 : 0
            },
            ByCategory = byCategory,
            ByType = byType
        };
    }

    private async Task<object> GetThemeEvolutionAsync(Guid userId, CancellationToken cancellationToken)
    {
        var analyses = await context.AssessmentAnalyses
            .Include(a => a.Assessment)
            .Where(a => a.Assessment.UserId == userId)
            .OrderBy(a => a.AnalyzedAt)
            .ToListAsync(cancellationToken);

        if (!analyses.Any())
        {
            return new { Message = "No theme data available" };
        }

        // Get theme frequency over time
        var themeEvolution = analyses
            .Select(a => new
            {
                Week = a.Assessment.WeekStartDate,
                Themes = a.ExtractedThemes
            })
            .ToList();

        // Calculate theme persistence
        var allThemes = analyses.SelectMany(a => a.ExtractedThemes).Distinct().ToList();
        var themeFrequency = allThemes.ToDictionary(
            theme => theme,
            theme => analyses.Count(a => a.ExtractedThemes.Contains(theme))
        );

        var persistentThemes = themeFrequency
            .Where(kvp => kvp.Value >= Math.Max(2, analyses.Count * 0.3))
            .OrderByDescending(kvp => kvp.Value)
            .Take(5)
            .ToDictionary(kvp => kvp.Key, kvp => kvp.Value);

        return new
        {
            Evolution = themeEvolution,
            PersistentThemes = persistentThemes,
            TotalUniqueThemes = allThemes.Count,
            AverageThemesPerWeek = analyses.Average(a => a.ExtractedThemes.Count)
        };
    }

    private async Task<double> CalculateAverageCompletionTimeAsync(Guid userId, CancellationToken cancellationToken)
    {
        var completedAssessments = await context.WeeklyAssessments
            .Where(a => a.UserId == userId &&
                       a.Status == AssessmentStatus.Completed &&
                       a.CompletedAt.HasValue)
            .ToListAsync(cancellationToken);

        if (!completedAssessments.Any())
            return 0;

        var completionTimes = completedAssessments
            .Select(a => (a.CompletedAt!.Value - a.CreatedAt).TotalHours)
            .ToList();

        return completionTimes.Average();
    }

    private static double CalculateStandardDeviation(List<double> values)
    {
        if (values.Count <= 1)
            return 0;

        var average = values.Average();
        var sumOfSquares = values.Sum(v => Math.Pow(v - average, 2));
        return Math.Sqrt(sumOfSquares / (values.Count - 1));
    }

    private static string CalculateMoodTrend(List<double> moodScores)
    {
        if (moodScores.Count < 2)
            return "Insufficient data";

        var firstHalf = moodScores.Take(moodScores.Count / 2).Average();
        var secondHalf = moodScores.Skip(moodScores.Count / 2).Average();
        var difference = secondHalf - firstHalf;

        return difference switch
        {
            > 0.5 => "Improving",
            < -0.5 => "Declining",
            _ => "Stable"
        };
    }
}
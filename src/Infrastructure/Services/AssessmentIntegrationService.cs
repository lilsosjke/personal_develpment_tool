using Application.Abstractions.Data;
using Application.Abstractions.Services;
using Application.Assessments.Common;
using Domain.Assessments;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Infrastructure.Services;

internal sealed class AssessmentIntegrationService(
    IApplicationDbContext context,
    ILogger<AssessmentIntegrationService> logger)
    : IAssessmentIntegrationService
{
    public async Task<AssessmentDashboardData> GetDashboardDataAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        try
        {
            logger.LogDebug("Getting assessment dashboard data for user {UserId}", userId);

            // Get active assessment
            var activeAssessment = await context.WeeklyAssessments
                .Include(a => a.Messages)
                .Where(a => a.UserId == userId && a.Status == AssessmentStatus.InProgress)
                .OrderByDescending(a => a.CreatedAt)
                .FirstOrDefaultAsync(cancellationToken);

            // Get recent completed assessment for mood data
            var recentAssessment = await context.WeeklyAssessments
                .Include(a => a.Analysis)
                .Where(a => a.UserId == userId && a.Status == AssessmentStatus.Completed)
                .OrderByDescending(a => a.CompletedAt)
                .FirstOrDefaultAsync(cancellationToken);

            // Get assessment statistics
            var completedCount = await context.WeeklyAssessments
                .CountAsync(a => a.UserId == userId && a.Status == AssessmentStatus.Completed, cancellationToken);

            // Get advice statistics
            var activeAdviceCount = await context.GeneratedAdvice
                .Include(a => a.Assessment)
                .CountAsync(a => a.Assessment.UserId == userId && a.Status == AdviceStatus.Active, cancellationToken);

            var now = DateTime.UtcNow;
            var overdueAdviceCount = await context.GeneratedAdvice
                .Include(a => a.Assessment)
                .CountAsync(a => a.Assessment.UserId == userId &&
                               a.Status == AdviceStatus.Active &&
                               a.TaskDueDate.HasValue &&
                               a.TaskDueDate.Value < now, cancellationToken);

            // Get recent themes
            var recentThemes = await GetRecentThemesAsync(userId, cancellationToken);

            // Calculate mood trend
            var moodTrend = await CalculateMoodTrendAsync(userId, cancellationToken);

            var dashboardData = new AssessmentDashboardData
            {
                ActiveAssessment = activeAssessment != null ? new ActiveAssessmentSummary
                {
                    Id = activeAssessment.Id,
                    WeekStartDate = activeAssessment.WeekStartDate,
                    ConversationProgress = CalculateProgress(activeAssessment.Messages),
                    MessageCount = activeAssessment.Messages.Count,
                    LastBotMessage = GetLastBotMessage(activeAssessment.Messages)
                } : null,
                CurrentMoodScore = recentAssessment?.Analysis?.MoodScore,
                MoodTrend = moodTrend,
                CompletedAssessments = completedCount,
                ActiveAdviceCount = activeAdviceCount,
                OverdueAdviceCount = overdueAdviceCount,
                RecentThemes = recentThemes
            };

            return dashboardData;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error getting assessment dashboard data for user {UserId}", userId);
            throw;
        }
    }

    public async Task<HabitMoodCorrelation> GetHabitMoodCorrelationAsync(Guid userId, int weeksBack = 12, CancellationToken cancellationToken = default)
    {
        try
        {
            logger.LogDebug("Calculating habit-mood correlation for user {UserId}", userId);

            var cutoffDate = DateTime.UtcNow.Date.AddDays(-weeksBack * 7);

            // Get assessment data with mood scores
            var assessments = await context.WeeklyAssessments
                .Include(a => a.Analysis)
                .Where(a => a.UserId == userId &&
                           a.Status == AssessmentStatus.Completed &&
                           a.WeekStartDate >= cutoffDate &&
                           a.Analysis != null)
                .OrderBy(a => a.WeekStartDate)
                .ToListAsync(cancellationToken);

            var dataPoints = new List<HabitMoodDataPoint>();

            foreach (var assessment in assessments)
            {
                // Get habit completion data for the same week
                var weekStart = assessment.WeekStartDate;
                var weekEnd = weekStart.AddDays(7);

                var habitEntries = await context.HabitEntries
                    .Where(he => he.UserId == userId &&
                                he.CompletedAt >= weekStart &&
                                he.CompletedAt < weekEnd)
                    .CountAsync(cancellationToken);

                var totalHabits = await context.Habits
                    .Where(h => h.UserId == userId &&
                               h.IsActive &&
                               h.StartDate <= weekStart)
                    .CountAsync(cancellationToken);

                if (totalHabits > 0)
                {
                    var completionRate = (double)habitEntries / (totalHabits * 7); // Assuming daily habits

                    dataPoints.Add(new HabitMoodDataPoint
                    {
                        WeekStartDate = weekStart,
                        MoodScore = assessment.Analysis!.MoodScore,
                        HabitCompletionRate = Math.Min(1.0, completionRate),
                        CompletedHabits = habitEntries,
                        TotalHabits = totalHabits
                    });
                }
            }

            var correlation = CalculateCorrelation(dataPoints);

            return new HabitMoodCorrelation
            {
                CorrelationCoefficient = correlation,
                DataPoints = dataPoints,
                Interpretation = InterpretCorrelation(correlation)
            };
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error calculating habit-mood correlation for user {UserId}", userId);
            throw;
        }
    }

    public async Task<AssessmentAnalytics> GetAnalyticsDataAsync(Guid userId, DateTime? fromDate = null, CancellationToken cancellationToken = default)
    {
        try
        {
            var cutoffDate = fromDate ?? DateTime.UtcNow.Date.AddDays(-90); // Default 3 months

            var assessments = await context.WeeklyAssessments
                .Include(a => a.Analysis)
                .Where(a => a.UserId == userId &&
                           a.Status == AssessmentStatus.Completed &&
                           a.WeekStartDate >= cutoffDate)
                .ToListAsync(cancellationToken);

            var analyses = assessments.Where(a => a.Analysis != null).Select(a => a.Analysis!).ToList();

            // Calculate mood improvement
            var moodImprovement = 0.0;
            if (analyses.Count >= 2)
            {
                var firstMood = analyses.OrderBy(a => a.AnalyzedAt).First().MoodScore;
                var lastMood = analyses.OrderByDescending(a => a.AnalyzedAt).First().MoodScore;
                moodImprovement = lastMood - firstMood;
            }

            // Get top themes
            var allThemes = analyses.SelectMany(a => a.ExtractedThemes);
            var topThemes = allThemes
                .GroupBy(theme => theme)
                .OrderByDescending(g => g.Count())
                .Take(5)
                .Select(g => g.Key)
                .ToList();

            // Get common challenges
            var allChallenges = analyses.SelectMany(a => a.Challenges);
            var commonChallenges = allChallenges
                .GroupBy(c => c.Category)
                .OrderByDescending(g => g.Count())
                .Take(3)
                .Select(g => g.Key)
                .ToList();

            // Calculate advice completion rate
            var totalAdvice = await context.GeneratedAdvice
                .Include(a => a.Assessment)
                .CountAsync(a => a.Assessment.UserId == userId &&
                               a.GeneratedAt >= cutoffDate, cancellationToken);

            var completedAdvice = await context.GeneratedAdvice
                .Include(a => a.Assessment)
                .CountAsync(a => a.Assessment.UserId == userId &&
                               a.Status == AdviceStatus.Completed &&
                               a.GeneratedAt >= cutoffDate, cancellationToken);

            var adviceCompletionRate = totalAdvice > 0 ? (int)((double)completedAdvice / totalAdvice * 100) : 0;

            return new AssessmentAnalytics
            {
                TotalAssessments = assessments.Count,
                AverageMoodScore = analyses.Any() ? analyses.Average(a => a.MoodScore) : 0,
                MoodImprovement = moodImprovement,
                TopThemes = topThemes,
                CommonChallenges = commonChallenges,
                AdviceCompletionRate = adviceCompletionRate
            };
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error getting analytics data for user {UserId}", userId);
            throw;
        }
    }

    public async Task<List<AssessmentWidget>> GetDashboardWidgetsAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        try
        {
            var widgets = new List<AssessmentWidget>();

            // Mood Score Widget
            var recentMood = await GetRecentMoodScoreAsync(userId, cancellationToken);
            if (recentMood.HasValue)
            {
                widgets.Add(new AssessmentWidget
                {
                    Type = "mood-score",
                    Title = "Current Mood",
                    Data = new { Score = recentMood.Value, Trend = await CalculateMoodTrendAsync(userId, cancellationToken) },
                    Priority = 1,
                    IsActionable = false
                });
            }

            // Active Assessment Widget
            var activeAssessment = await context.WeeklyAssessments
                .Where(a => a.UserId == userId && a.Status == AssessmentStatus.InProgress)
                .FirstOrDefaultAsync(cancellationToken);

            if (activeAssessment != null)
            {
                widgets.Add(new AssessmentWidget
                {
                    Type = "active-assessment",
                    Title = "Continue Assessment",
                    Data = new { AssessmentId = activeAssessment.Id, WeekStart = activeAssessment.WeekStartDate },
                    Priority = 2,
                    IsActionable = true
                });
            }

            // Overdue Advice Widget
            var overdueCount = await GetOverdueAdviceCountAsync(userId, cancellationToken);
            if (overdueCount > 0)
            {
                widgets.Add(new AssessmentWidget
                {
                    Type = "overdue-advice",
                    Title = "Overdue Tasks",
                    Data = new { Count = overdueCount },
                    Priority = 3,
                    IsActionable = true
                });
            }

            return widgets.OrderBy(w => w.Priority).ToList();
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error getting dashboard widgets for user {UserId}", userId);
            throw;
        }
    }

    public async Task<List<PersonalInsight>> GetPersonalInsightsAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        try
        {
            var insights = new List<PersonalInsight>();

            // Mood trend insight
            var moodTrend = await CalculateMoodTrendAsync(userId, cancellationToken);
            if (Math.Abs(moodTrend) > 0.5)
            {
                insights.Add(new PersonalInsight
                {
                    Title = moodTrend > 0 ? "Mood Improving" : "Mood Declining",
                    Description = moodTrend > 0
                        ? "Your mood has been trending upward recently. Keep up the great work!"
                        : "Your mood has been declining. Consider focusing on self-care activities.",
                    Category = "Mood",
                    Confidence = Math.Min(0.9, Math.Abs(moodTrend) / 2),
                    ActionSuggestion = moodTrend < 0 ? "Try completing some of your active advice items" : null,
                    GeneratedAt = DateTime.UtcNow
                });
            }

            // Habit correlation insight
            var correlation = await GetHabitMoodCorrelationAsync(userId, 8, cancellationToken);
            if (Math.Abs(correlation.CorrelationCoefficient) > 0.3)
            {
                insights.Add(new PersonalInsight
                {
                    Title = "Habit-Mood Connection",
                    Description = correlation.CorrelationCoefficient > 0
                        ? "Your mood tends to improve when you complete more habits"
                        : "There might be a complex relationship between your habits and mood",
                    Category = "Habits",
                    Confidence = Math.Min(0.8, Math.Abs(correlation.CorrelationCoefficient)),
                    ActionSuggestion = "Focus on maintaining consistent habit completion",
                    GeneratedAt = DateTime.UtcNow
                });
            }

            return insights;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error getting personal insights for user {UserId}", userId);
            throw;
        }
    }

    // Helper methods
    private static int CalculateProgress(List<ConversationMessage> messages)
    {
        var categories = new[] { "achievements", "mood", "challenges", "future" };
        var userResponses = messages.Where(m => m.Type == MessageType.UserResponse).ToList();
        var categoriesWithResponses = userResponses
            .Select(m => m.QuestionCategory)
            .Where(c => !string.IsNullOrEmpty(c))
            .Distinct()
            .Count();

        return (int)((double)categoriesWithResponses / categories.Length * 100);
    }

    private static string? GetLastBotMessage(List<ConversationMessage> messages)
    {
        return messages
            .Where(m => m.Type == MessageType.BotQuestion || m.Type == MessageType.BotAcknowledgment)
            .OrderByDescending(m => m.SequenceNumber)
            .FirstOrDefault()?.Content;
    }

    private async Task<List<string>> GetRecentThemesAsync(Guid userId, CancellationToken cancellationToken)
    {
        var recentAnalyses = await context.AssessmentAnalyses
            .Include(a => a.Assessment)
            .Where(a => a.Assessment.UserId == userId)
            .OrderByDescending(a => a.AnalyzedAt)
            .Take(3)
            .ToListAsync(cancellationToken);

        return recentAnalyses
            .SelectMany(a => a.ExtractedThemes)
            .GroupBy(theme => theme)
            .OrderByDescending(g => g.Count())
            .Take(5)
            .Select(g => g.Key)
            .ToList();
    }

    private async Task<double> CalculateMoodTrendAsync(Guid userId, CancellationToken cancellationToken)
    {
        var recentAnalyses = await context.AssessmentAnalyses
            .Include(a => a.Assessment)
            .Where(a => a.Assessment.UserId == userId)
            .OrderByDescending(a => a.AnalyzedAt)
            .Take(4)
            .ToListAsync(cancellationToken);

        if (recentAnalyses.Count < 2)
            return 0;

        var moodScores = recentAnalyses.OrderBy(a => a.AnalyzedAt).Select(a => a.MoodScore).ToList();

        // Simple linear trend calculation
        var n = moodScores.Count;
        var sumX = 0.0;
        var sumY = 0.0;
        var sumXY = 0.0;
        var sumX2 = 0.0;

        for (int i = 0; i < n; i++)
        {
            var x = i + 1;
            var y = moodScores[i];

            sumX += x;
            sumY += y;
            sumXY += x * y;
            sumX2 += x * x;
        }

        return (n * sumXY - sumX * sumY) / (n * sumX2 - sumX * sumX);
    }

    private async Task<double?> GetRecentMoodScoreAsync(Guid userId, CancellationToken cancellationToken)
    {
        var recentAnalysis = await context.AssessmentAnalyses
            .Include(a => a.Assessment)
            .Where(a => a.Assessment.UserId == userId)
            .OrderByDescending(a => a.AnalyzedAt)
            .FirstOrDefaultAsync(cancellationToken);

        return recentAnalysis?.MoodScore;
    }

    private async Task<int> GetOverdueAdviceCountAsync(Guid userId, CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;
        return await context.GeneratedAdvice
            .Include(a => a.Assessment)
            .CountAsync(a => a.Assessment.UserId == userId &&
                           a.Status == AdviceStatus.Active &&
                           a.TaskDueDate.HasValue &&
                           a.TaskDueDate.Value < now, cancellationToken);
    }

    private static double CalculateCorrelation(List<HabitMoodDataPoint> dataPoints)
    {
        if (dataPoints.Count < 2)
            return 0;

        var n = dataPoints.Count;
        var sumX = dataPoints.Sum(dp => dp.HabitCompletionRate);
        var sumY = dataPoints.Sum(dp => dp.MoodScore);
        var sumXY = dataPoints.Sum(dp => dp.HabitCompletionRate * dp.MoodScore);
        var sumX2 = dataPoints.Sum(dp => dp.HabitCompletionRate * dp.HabitCompletionRate);
        var sumY2 = dataPoints.Sum(dp => dp.MoodScore * dp.MoodScore);

        var numerator = n * sumXY - sumX * sumY;
        var denominator = Math.Sqrt((n * sumX2 - sumX * sumX) * (n * sumY2 - sumY * sumY));

        return denominator != 0 ? numerator / denominator : 0;
    }

    private static string InterpretCorrelation(double correlation)
    {
        return Math.Abs(correlation) switch
        {
            >= 0.7 => correlation > 0 ? "Strong positive correlation" : "Strong negative correlation",
            >= 0.3 => correlation > 0 ? "Moderate positive correlation" : "Moderate negative correlation",
            >= 0.1 => correlation > 0 ? "Weak positive correlation" : "Weak negative correlation",
            _ => "No significant correlation"
        };
    }
}
using Application.Abstractions.Authentication;
using Application.Abstractions.Caching;
using Application.Abstractions.Data;
using Application.Abstractions.Messaging;
using Domain.Assessments;
using Domain.Users;
using Microsoft.EntityFrameworkCore;
using SharedKernel;

namespace Application.Assessments.GetScoreboard;

/// <summary>
/// Optimized version of the scoreboard query handler with caching and performance improvements
/// </summary>
internal sealed class OptimizedGetScoreboardQueryHandler(
    IApplicationDbContext context,
    IUserContext userContext,
    ICacheService cacheService)
    : IQueryHandler<GetScoreboardQuery, ScoreboardResponse>
{
    private static readonly TimeSpan CacheExpiration = TimeSpan.FromMinutes(15);

    public async Task<Result<ScoreboardResponse>> Handle(GetScoreboardQuery query, CancellationToken cancellationToken)
    {
        if (query.UserId != userContext.UserId)
        {
            return Result.Failure<ScoreboardResponse>(UserErrors.Unauthorized());
        }

        // Generate cache key based on user and query parameters
        var cacheKey = $"scoreboard:{query.UserId}:{query.WeeksBack}";

        // Try to get cached result first
        var cachedResult = await cacheService.GetAsync<ScoreboardResponse>(cacheKey, cancellationToken);
        if (cachedResult != null)
        {
            return Result.Success(cachedResult);
        }

        // Calculate the result and cache it
        var result = await CalculateScoreboardAsync(query, cancellationToken);
        
        if (result.IsSuccess)
        {
            await cacheService.SetAsync(cacheKey, result.Value, CacheExpiration, cancellationToken);
        }

        return result;
    }

    private async Task<Result<ScoreboardResponse>> CalculateScoreboardAsync(GetScoreboardQuery query, CancellationToken cancellationToken)
    {
        var cutoffDate = DateTime.UtcNow.Date.AddDays(-query.WeeksBack * 7);

        // Use optimized query extensions for better performance
        var assessments = await context.WeeklyAssessments
            .ForScoreboard(query.UserId)
            .Where(a => a.WeekStartDate >= cutoffDate)
            .ToListAsync(cancellationToken);

        var completedAssessments = assessments.Where(a => a.Status == AssessmentStatus.Completed).ToList();

        // Parallel calculation of metrics for better performance
        var metricsTask = Task.Run(() => CalculateBasicMetrics(assessments, completedAssessments), cancellationToken);
        var moodTask = Task.Run(() => CalculateMoodMetrics(completedAssessments), cancellationToken);
        var themeTask = Task.Run(() => CalculateThemeMetrics(completedAssessments), cancellationToken);
        var challengeTask = Task.Run(() => CalculateChallengeMetrics(completedAssessments), cancellationToken);
        var trendTask = Task.Run(() => CalculateTrendMetrics(completedAssessments), cancellationToken);

        await Task.WhenAll(metricsTask, moodTask, themeTask, challengeTask, trendTask);

        var basicMetrics = await metricsTask;
        var moodMetrics = await moodTask;
        var themeMetrics = await themeTask;
        var challengeMetrics = await challengeTask;
        var trendMetrics = await trendTask;

        var response = new ScoreboardResponse
        {
            TotalAssessments = basicMetrics.TotalAssessments,
            CompletedAssessments = basicMetrics.CompletedAssessments,
            CompletionRate = basicMetrics.CompletionRate,
            CurrentStreak = basicMetrics.CurrentStreak,
            LongestStreak = basicMetrics.LongestStreak,
            
            AverageMoodScore = moodMetrics.AverageMoodScore,
            MoodTrend = moodMetrics.MoodTrend,
            MoodDistribution = moodMetrics.MoodDistribution,
            
            TopThemes = themeMetrics.TopThemes,
            ThemeFrequencies = themeMetrics.ThemeFrequencies,
            
            CommonChallenges = challengeMetrics.CommonChallenges,
            ChallengeCategories = challengeMetrics.ChallengeCategories,
            
            WeeklyTrends = trendMetrics.WeeklyTrends,
            MonthlyProgress = trendMetrics.MonthlyProgress
        };

        return Result.Success(response);
    }

    private static BasicMetrics CalculateBasicMetrics(List<WeeklyAssessment> assessments, List<WeeklyAssessment> completedAssessments)
    {
        var totalAssessments = assessments.Count;
        var completedCount = completedAssessments.Count;
        var completionRate = totalAssessments > 0 ? (double)completedCount / totalAssessments : 0;

        // Calculate streaks efficiently
        var sortedAssessments = assessments.OrderByDescending(a => a.WeekStartDate).ToList();
        var (currentStreak, longestStreak) = CalculateStreaks(sortedAssessments);

        return new BasicMetrics
        {
            TotalAssessments = totalAssessments,
            CompletedAssessments = completedCount,
            CompletionRate = completionRate,
            CurrentStreak = currentStreak,
            LongestStreak = longestStreak
        };
    }

    private static MoodMetrics CalculateMoodMetrics(List<WeeklyAssessment> completedAssessments)
    {
        var moodScores = completedAssessments
            .Where(a => a.Analysis != null)
            .Select(a => a.Analysis!.MoodScore)
            .ToList();

        if (!moodScores.Any())
        {
            return new MoodMetrics
            {
                AverageMoodScore = 0,
                MoodTrend = "stable",
                MoodDistribution = new Dictionary<string, int>()
            };
        }

        var averageMoodScore = moodScores.Average();
        var moodTrend = CalculateMoodTrend(completedAssessments);
        var moodDistribution = CalculateMoodDistribution(moodScores);

        return new MoodMetrics
        {
            AverageMoodScore = averageMoodScore,
            MoodTrend = moodTrend,
            MoodDistribution = moodDistribution
        };
    }

    private static ThemeMetrics CalculateThemeMetrics(List<WeeklyAssessment> completedAssessments)
    {
        var allThemes = completedAssessments
            .Where(a => a.Analysis != null)
            .SelectMany(a => a.Analysis!.ExtractedThemes)
            .ToList();

        var themeFrequencies = allThemes
            .GroupBy(theme => theme, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.Count());

        var topThemes = themeFrequencies
            .OrderByDescending(kvp => kvp.Value)
            .Take(5)
            .Select(kvp => kvp.Key)
            .ToList();

        return new ThemeMetrics
        {
            TopThemes = topThemes,
            ThemeFrequencies = themeFrequencies
        };
    }

    private static ChallengeMetrics CalculateChallengeMetrics(List<WeeklyAssessment> completedAssessments)
    {
        var allChallenges = completedAssessments
            .Where(a => a.Analysis != null)
            .SelectMany(a => a.Analysis!.Challenges)
            .ToList();

        var challengeCategories = allChallenges
            .GroupBy(c => c.Category)
            .ToDictionary(g => g.Key.ToString(), g => g.Count());

        var commonChallenges = allChallenges
            .GroupBy(c => c.Description, StringComparer.OrdinalIgnoreCase)
            .OrderByDescending(g => g.Count())
            .Take(3)
            .Select(g => g.Key)
            .ToList();

        return new ChallengeMetrics
        {
            CommonChallenges = commonChallenges,
            ChallengeCategories = challengeCategories
        };
    }

    private static TrendMetrics CalculateTrendMetrics(List<WeeklyAssessment> completedAssessments)
    {
        var weeklyTrends = completedAssessments
            .Where(a => a.Analysis != null)
            .OrderBy(a => a.WeekStartDate)
            .Select(a => new WeeklyTrend
            {
                WeekStartDate = a.WeekStartDate,
                MoodScore = a.Analysis!.MoodScore,
                CompletionStatus = a.Status.ToString()
            })
            .ToList();

        var monthlyProgress = CalculateMonthlyProgress(completedAssessments);

        return new TrendMetrics
        {
            WeeklyTrends = weeklyTrends,
            MonthlyProgress = monthlyProgress
        };
    }

    private static (int currentStreak, int longestStreak) CalculateStreaks(List<WeeklyAssessment> sortedAssessments)
    {
        if (!sortedAssessments.Any())
            return (0, 0);

        var currentStreak = 0;
        var longestStreak = 0;
        var tempStreak = 0;

        var expectedDate = DateTime.UtcNow.Date.AddDays(-(int)DateTime.UtcNow.DayOfWeek + 1); // Current week Monday

        foreach (var assessment in sortedAssessments)
        {
            if (assessment.Status == AssessmentStatus.Completed && assessment.WeekStartDate.Date == expectedDate.Date)
            {
                tempStreak++;
                if (currentStreak == 0) // First streak calculation
                    currentStreak = tempStreak;
            }
            else
            {
                longestStreak = Math.Max(longestStreak, tempStreak);
                tempStreak = 0;
                if (currentStreak > 0) // End of current streak
                    currentStreak = 0;
            }

            expectedDate = expectedDate.AddDays(-7); // Previous week
        }

        longestStreak = Math.Max(longestStreak, tempStreak);
        return (currentStreak, longestStreak);
    }

    private static string CalculateMoodTrend(List<WeeklyAssessment> completedAssessments)
    {
        var recentAssessments = completedAssessments
            .Where(a => a.Analysis != null)
            .OrderByDescending(a => a.WeekStartDate)
            .Take(4)
            .ToList();

        if (recentAssessments.Count < 2)
            return "stable";

        var recentAverage = recentAssessments.Take(2).Average(a => a.Analysis!.MoodScore);
        var olderAverage = recentAssessments.Skip(2).Average(a => a.Analysis!.MoodScore);

        var difference = recentAverage - olderAverage;

        return difference switch
        {
            > 0.5 => "improving",
            < -0.5 => "declining",
            _ => "stable"
        };
    }

    private static Dictionary<string, int> CalculateMoodDistribution(List<double> moodScores)
    {
        return moodScores
            .GroupBy(score => score switch
            {
                >= 8 => "Excellent",
                >= 6 => "Good",
                >= 4 => "Fair",
                _ => "Poor"
            })
            .ToDictionary(g => g.Key, g => g.Count());
    }

    private static List<MonthlyProgress> CalculateMonthlyProgress(List<WeeklyAssessment> completedAssessments)
    {
        return completedAssessments
            .Where(a => a.Analysis != null)
            .GroupBy(a => new { a.WeekStartDate.Year, a.WeekStartDate.Month })
            .Select(g => new MonthlyProgress
            {
                Month = new DateTime(g.Key.Year, g.Key.Month, 1).ToString("yyyy-MM"),
                AverageMoodScore = g.Average(a => a.Analysis!.MoodScore),
                CompletedAssessments = g.Count()
            })
            .OrderBy(mp => mp.Month)
            .ToList();
    }

    // Helper classes for organizing calculation results
    private record BasicMetrics
    {
        public int TotalAssessments { get; init; }
        public int CompletedAssessments { get; init; }
        public double CompletionRate { get; init; }
        public int CurrentStreak { get; init; }
        public int LongestStreak { get; init; }
    }

    private record MoodMetrics
    {
        public double AverageMoodScore { get; init; }
        public string MoodTrend { get; init; } = string.Empty;
        public Dictionary<string, int> MoodDistribution { get; init; } = new();
    }

    private record ThemeMetrics
    {
        public List<string> TopThemes { get; init; } = new();
        public Dictionary<string, int> ThemeFrequencies { get; init; } = new();
    }

    private record ChallengeMetrics
    {
        public List<string> CommonChallenges { get; init; } = new();
        public Dictionary<string, int> ChallengeCategories { get; init; } = new();
    }

    private record TrendMetrics
    {
        public List<WeeklyTrend> WeeklyTrends { get; init; } = new();
        public List<MonthlyProgress> MonthlyProgress { get; init; } = new();
    }
}
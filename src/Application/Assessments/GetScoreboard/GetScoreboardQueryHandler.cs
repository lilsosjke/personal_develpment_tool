using Application.Abstractions.Authentication;
using Application.Abstractions.Data;
using Application.Abstractions.Messaging;
using Domain.Assessments;
using Domain.Users;
using Microsoft.EntityFrameworkCore;
using SharedKernel;

namespace Application.Assessments.GetScoreboard;

internal sealed class GetScoreboardQueryHandler(
    IApplicationDbContext context,
    IUserContext userContext)
    : IQueryHandler<GetScoreboardQuery, ScoreboardResponse>
{
    public async Task<Result<ScoreboardResponse>> Handle(GetScoreboardQuery query, CancellationToken cancellationToken)
    {
        if (query.UserId != userContext.UserId)
        {
            return Result.Failure<ScoreboardResponse>(UserErrors.Unauthorized());
        }

        var cutoffDate = DateTime.UtcNow.Date.AddDays(-query.WeeksBack * 7);

        var assessments = await context.WeeklyAssessments
            .Include(a => a.Analysis)
            .Where(a => a.UserId == query.UserId && a.WeekStartDate >= cutoffDate)
            .OrderBy(a => a.WeekStartDate)
            .ToListAsync(cancellationToken);

        var completedAssessments = assessments.Where(a => a.Status == AssessmentStatus.Completed).ToList();

        // Calculate basic metrics
        var totalAssessments = assessments.Count;
        var completedCount = completedAssessments.Count;
        var completionRate = totalAssessments > 0 ? (double)completedCount / totalAssessments : 0;

        // Calculate mood metrics
        var moodScores = completedAssessments
            .Where(a => a.Analysis != null)
            .Select(a => a.Analysis!.MoodScore)
            .ToList();

        var averageMoodScore = moodScores.Any() ? moodScores.Average() : 0;
        var moodTrend = CalculateMoodTrend(completedAssessments);

        // Calculate theme frequencies
        var allThemes = completedAssessments
            .Where(a => a.Analysis != null)
            .SelectMany(a => a.Analysis!.ExtractedThemes)
            .ToList();

        var themeFrequencies = allThemes
            .GroupBy(theme => theme)
            .Select(g => new ThemeFrequency
            {
                Theme = g.Key,
                Count = g.Count(),
                Percentage = allThemes.Count > 0 ? (double)g.Count() / allThemes.Count * 100 : 0
            })
            .OrderByDescending(tf => tf.Count)
            .Take(10)
            .ToList();

        var topThemes = themeFrequencies.Take(5).Select(tf => tf.Theme).ToList();

        // Generate weekly mood data
        var weeklyMoodData = GenerateWeeklyMoodData(assessments, query.WeeksBack);

        // Calculate streaks
        var currentStreak = CalculateCurrentStreak(assessments);
        var longestStreak = CalculateLongestStreak(assessments);

        var response = new ScoreboardResponse
        {
            AverageMoodScore = Math.Round(averageMoodScore, 1),
            MoodTrend = Math.Round(moodTrend, 2),
            TotalAssessments = totalAssessments,
            CompletedAssessments = completedCount,
            CompletionRate = Math.Round(completionRate * 100, 1),
            TopThemes = topThemes,
            WeeklyMoodData = weeklyMoodData,
            ThemeFrequencies = themeFrequencies,
            CurrentStreak = currentStreak,
            LongestStreak = longestStreak
        };

        return Result.Success(response);
    }

    private static double CalculateMoodTrend(List<WeeklyAssessment> completedAssessments)
    {
        var moodData = completedAssessments
            .Where(a => a.Analysis != null)
            .OrderBy(a => a.WeekStartDate)
            .Select(a => a.Analysis!.MoodScore)
            .ToList();

        if (moodData.Count < 2)
            return 0;

        // Simple linear trend calculation
        var n = moodData.Count;
        var sumX = 0.0;
        var sumY = 0.0;
        var sumXY = 0.0;
        var sumX2 = 0.0;

        for (int i = 0; i < n; i++)
        {
            var x = i + 1; // Week number
            var y = moodData[i]; // Mood score

            sumX += x;
            sumY += y;
            sumXY += x * y;
            sumX2 += x * x;
        }

        var slope = (n * sumXY - sumX * sumY) / (n * sumX2 - sumX * sumX);
        return slope;
    }

    private static List<WeeklyMoodData> GenerateWeeklyMoodData(List<WeeklyAssessment> assessments, int weeksBack)
    {
        var weeklyData = new List<WeeklyMoodData>();
        var today = DateTime.UtcNow.Date;

        for (int i = weeksBack - 1; i >= 0; i--)
        {
            var weekStart = today.AddDays(-i * 7 - (int)today.DayOfWeek);
            var assessment = assessments.FirstOrDefault(a => a.WeekStartDate.Date == weekStart.Date);

            weeklyData.Add(new WeeklyMoodData
            {
                WeekStartDate = weekStart,
                MoodScore = assessment?.Analysis?.MoodScore ?? 0,
                IsCompleted = assessment?.Status == AssessmentStatus.Completed
            });
        }

        return weeklyData;
    }

    private static AssessmentStreak CalculateCurrentStreak(List<WeeklyAssessment> assessments)
    {
        var completedAssessments = assessments
            .Where(a => a.Status == AssessmentStatus.Completed)
            .OrderByDescending(a => a.WeekStartDate)
            .ToList();

        if (!completedAssessments.Any())
            return new AssessmentStreak();

        var streak = 0;
        var today = DateTime.UtcNow.Date;
        var currentWeekStart = today.AddDays(-(int)today.DayOfWeek);
        DateTime? streakStart = null;
        DateTime? streakEnd = null;

        // Check each week going backwards
        for (int i = 0; i < 52; i++) // Max 1 year back
        {
            var weekStart = currentWeekStart.AddDays(-i * 7);
            var hasAssessment = completedAssessments.Any(a => a.WeekStartDate.Date == weekStart.Date);

            if (hasAssessment)
            {
                if (streak == 0)
                {
                    streakEnd = weekStart.AddDays(6);
                }
                streakStart = weekStart;
                streak++;
            }
            else
            {
                break; // Streak broken
            }
        }

        return new AssessmentStreak
        {
            WeekCount = streak,
            StartDate = streakStart,
            EndDate = streakEnd
        };
    }

    private static AssessmentStreak CalculateLongestStreak(List<WeeklyAssessment> assessments)
    {
        var completedAssessments = assessments
            .Where(a => a.Status == AssessmentStatus.Completed)
            .OrderBy(a => a.WeekStartDate)
            .ToList();

        if (!completedAssessments.Any())
            return new AssessmentStreak();

        var longestStreak = 0;
        var currentStreak = 0;
        DateTime? longestStart = null;
        DateTime? longestEnd = null;
        DateTime? currentStart = null;

        for (int i = 0; i < completedAssessments.Count; i++)
        {
            var current = completedAssessments[i];

            if (i == 0)
            {
                currentStreak = 1;
                currentStart = current.WeekStartDate;
            }
            else
            {
                var previous = completedAssessments[i - 1];
                var expectedWeekStart = previous.WeekStartDate.AddDays(7);

                if (current.WeekStartDate.Date == expectedWeekStart.Date)
                {
                    // Consecutive week
                    currentStreak++;
                }
                else
                {
                    // Streak broken, check if it's the longest
                    if (currentStreak > longestStreak)
                    {
                        longestStreak = currentStreak;
                        longestStart = currentStart;
                        longestEnd = previous.WeekStartDate.AddDays(6);
                    }

                    // Start new streak
                    currentStreak = 1;
                    currentStart = current.WeekStartDate;
                }
            }
        }

        // Check final streak
        if (currentStreak > longestStreak)
        {
            longestStreak = currentStreak;
            longestStart = currentStart;
            longestEnd = completedAssessments.Last().WeekStartDate.AddDays(6);
        }

        return new AssessmentStreak
        {
            WeekCount = longestStreak,
            StartDate = longestStart,
            EndDate = longestEnd
        };
    }
}
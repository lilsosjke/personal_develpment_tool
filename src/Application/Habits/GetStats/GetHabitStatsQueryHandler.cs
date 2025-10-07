using Application.Abstractions.Authentication;
using Application.Abstractions.Data;
using Application.Abstractions.Messaging;
using Domain.Habits;
using Domain.Users;
using Microsoft.EntityFrameworkCore;
using SharedKernel;

namespace Application.Habits.GetStats;

internal sealed class GetHabitStatsQueryHandler(IApplicationDbContext context, IUserContext userContext)
    : IQueryHandler<GetHabitStatsQuery, HabitStatsResponse>
{
    public async Task<Result<HabitStatsResponse>> Handle(GetHabitStatsQuery query, CancellationToken cancellationToken)
    {
        if (query.UserId != userContext.UserId)
        {
            return Result.Failure<HabitStatsResponse>(UserErrors.Unauthorized());
        }

        var habit = await context.Habits
            .SingleOrDefaultAsync(h => h.Id == query.HabitId && h.UserId == query.UserId, cancellationToken);

        if (habit is null)
        {
            return Result.Failure<HabitStatsResponse>(HabitErrors.NotFound(query.HabitId));
        }

        var entries = await context.HabitEntries
            .Where(he => he.HabitId == query.HabitId)
            .OrderBy(he => he.CompletedAt)
            .ToListAsync(cancellationToken);

        var currentStreak = CalculateCurrentStreak(entries, habit.Frequency);
        var longestStreak = CalculateLongestStreak(entries, habit.Frequency);
        var completionRate = CalculateCompletionRate(entries, habit.StartDate, habit.Frequency);
        var weeklyStats = CalculateWeeklyStats(entries, habit.Frequency);
        var monthlyStats = CalculateMonthlyStats(entries, habit.Frequency);

        var response = new HabitStatsResponse
        {
            HabitId = habit.Id,
            HabitName = habit.Name,
            CurrentStreak = currentStreak,
            LongestStreak = longestStreak,
            CompletionRate = completionRate,
            TotalCompletions = entries.Count,
            LastCompletedAt = entries.LastOrDefault()?.CompletedAt,
            WeeklyStats = weeklyStats,
            MonthlyStats = monthlyStats
        };

        return response;
    }

    private static int CalculateCurrentStreak(List<HabitEntry> entries, HabitFrequency frequency)
    {
        if (!entries.Any())
            return 0;

        var today = DateTime.UtcNow.Date;
        var streak = 0;
        var currentDate = today;

        if (frequency == HabitFrequency.Daily)
        {
            while (entries.Any(e => e.CompletedAt.Date == currentDate))
            {
                streak++;
                currentDate = currentDate.AddDays(-1);
            }
        }
        else if (frequency == HabitFrequency.Weekly)
        {
            var startOfWeek = today.AddDays(-(int)today.DayOfWeek);
            currentDate = startOfWeek;

            while (entries.Any(e => e.CompletedAt.Date >= currentDate && e.CompletedAt.Date < currentDate.AddDays(7)))
            {
                streak++;
                currentDate = currentDate.AddDays(-7);
            }
        }
        else if (frequency == HabitFrequency.Monthly)
        {
            var startOfMonth = new DateTime(today.Year, today.Month, 1);
            currentDate = startOfMonth;

            while (entries.Any(e => e.CompletedAt.Date >= currentDate && e.CompletedAt.Date < currentDate.AddMonths(1)))
            {
                streak++;
                currentDate = currentDate.AddMonths(-1);
            }
        }

        return streak;
    }

    private static int CalculateLongestStreak(List<HabitEntry> entries, HabitFrequency frequency)
    {
        if (!entries.Any())
            return 0;

        var longestStreak = 0;
        var currentStreak = 0;
        var lastDate = DateTime.MinValue;

        foreach (var entry in entries.OrderBy(e => e.CompletedAt))
        {
            var entryDate = entry.CompletedAt.Date;
            var expectedNextDate = GetNextExpectedDate(lastDate, frequency);

            if (lastDate == DateTime.MinValue || entryDate == expectedNextDate)
            {
                currentStreak++;
            }
            else
            {
                longestStreak = Math.Max(longestStreak, currentStreak);
                currentStreak = 1;
            }

            lastDate = entryDate;
        }

        return Math.Max(longestStreak, currentStreak);
    }

    private static DateTime GetNextExpectedDate(DateTime lastDate, HabitFrequency frequency)
    {
        return frequency switch
        {
            HabitFrequency.Daily => lastDate.AddDays(1),
            HabitFrequency.Weekly => lastDate.AddDays(7),
            HabitFrequency.Monthly => lastDate.AddMonths(1),
            _ => lastDate.AddDays(1)
        };
    }

    private static double CalculateCompletionRate(List<HabitEntry> entries, DateTime startDate, HabitFrequency frequency)
    {
        var today = DateTime.UtcNow.Date;
        var daysSinceStart = (today - startDate.Date).Days + 1;

        if (daysSinceStart <= 0)
            return 0;

        int expectedCompletions = frequency switch
        {
            HabitFrequency.Daily => daysSinceStart,
            HabitFrequency.Weekly => (daysSinceStart / 7) + (daysSinceStart % 7 > 0 ? 1 : 0),
            HabitFrequency.Monthly => (daysSinceStart / 30) + (daysSinceStart % 30 > 0 ? 1 : 0),
            _ => 1
        };

        return expectedCompletions > 0 ? Math.Min(1.0, (double)entries.Count / expectedCompletions) : 0;
    }

    private static List<WeeklyStats> CalculateWeeklyStats(List<HabitEntry> entries, HabitFrequency frequency)
    {
        var weeklyStats = new List<WeeklyStats>();
        var today = DateTime.UtcNow.Date;
        var startOfWeek = today.AddDays(-(int)today.DayOfWeek);

        // Get last 12 weeks
        for (int i = 0; i < 12; i++)
        {
            var weekStart = startOfWeek.AddDays(-7 * i);
            var weekEnd = weekStart.AddDays(6);

            var completionsThisWeek = entries.Count(e => e.CompletedAt.Date >= weekStart && e.CompletedAt.Date <= weekEnd);

            var expectedCompletions = frequency switch
            {
                HabitFrequency.Daily => 7,
                HabitFrequency.Weekly => 1,
                HabitFrequency.Monthly => 0, // Monthly habits don't have weekly expectations
                _ => 1
            };

            var weeklyCompletionRate = expectedCompletions > 0 ? (double)completionsThisWeek / expectedCompletions : 0;

            weeklyStats.Add(new WeeklyStats
            {
                WeekStartDate = weekStart,
                CompletionsThisWeek = completionsThisWeek,
                WeeklyCompletionRate = Math.Min(1.0, weeklyCompletionRate)
            });
        }

        return weeklyStats.OrderBy(w => w.WeekStartDate).ToList();
    }

    private static List<MonthlyStats> CalculateMonthlyStats(List<HabitEntry> entries, HabitFrequency frequency)
    {
        var monthlyStats = new List<MonthlyStats>();
        var today = DateTime.UtcNow.Date;

        // Get last 12 months
        for (int i = 0; i < 12; i++)
        {
            var monthStart = new DateTime(today.Year, today.Month, 1).AddMonths(-i);
            var monthEnd = monthStart.AddMonths(1).AddDays(-1);

            var completionsThisMonth = entries.Count(e => e.CompletedAt.Date >= monthStart && e.CompletedAt.Date <= monthEnd);

            var daysInMonth = DateTime.DaysInMonth(monthStart.Year, monthStart.Month);
            var expectedCompletions = frequency switch
            {
                HabitFrequency.Daily => daysInMonth,
                HabitFrequency.Weekly => daysInMonth / 7,
                HabitFrequency.Monthly => 1,
                _ => 1
            };

            var monthlyCompletionRate = expectedCompletions > 0 ? (double)completionsThisMonth / expectedCompletions : 0;

            monthlyStats.Add(new MonthlyStats
            {
                Year = monthStart.Year,
                Month = monthStart.Month,
                CompletionsThisMonth = completionsThisMonth,
                MonthlyCompletionRate = Math.Min(1.0, monthlyCompletionRate)
            });
        }

        return monthlyStats.OrderBy(m => m.Year).ThenBy(m => m.Month).ToList();
    }
}
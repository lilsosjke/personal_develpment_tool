using Application.Abstractions.Authentication;
using Application.Abstractions.Data;
using Application.Abstractions.Messaging;
using Application.Habits.Get;
using Application.Notes.Get;
using Domain.Users;
using Microsoft.EntityFrameworkCore;
using SharedKernel;

namespace Application.Habits.GetDashboard;

internal sealed class GetDashboardQueryHandler(IApplicationDbContext context, IUserContext userContext)
    : IQueryHandler<GetDashboardQuery, DashboardResponse>
{
    public async Task<Result<DashboardResponse>> Handle(GetDashboardQuery query, CancellationToken cancellationToken)
    {
        if (query.UserId != userContext.UserId)
        {
            return Result.Failure<DashboardResponse>(UserErrors.Unauthorized());
        }

        var today = DateTime.UtcNow.Date;
        var weekAgo = today.AddDays(-7);

        // Optimize database queries by combining them where possible
        var dashboardDataTask = Task.WhenAll(
            // Get recent notes (last 5)
            context.Notes
                .Where(n => n.UserId == query.UserId)
                .OrderByDescending(n => n.CreatedAt)
                .Take(5)
                .Select(n => new NoteResponse
                {
                    Id = n.Id,
                    Title = n.Title,
                    Content = n.Content,
                    Category = n.Category,
                    CreatedAt = n.CreatedAt,
                    UpdatedAt = n.UpdatedAt,
                    Tags = n.Tags
                })
                .ToListAsync(cancellationToken),

            // Get active habits
            context.Habits
                .Where(h => h.UserId == query.UserId && h.IsActive)
                .ToListAsync(cancellationToken),

            // Get today's habit completions
            context.HabitEntries
                .Where(he => he.UserId == query.UserId && he.CompletedAt.Date == today)
                .Select(he => he.HabitId)
                .ToListAsync(cancellationToken),

            // Get total notes count
            context.Notes
                .CountAsync(n => n.UserId == query.UserId, cancellationToken),

            // Get notes created this week
            context.Notes
                .CountAsync(n => n.UserId == query.UserId && n.CreatedAt.Date >= weekAgo, cancellationToken)
        );

        var dashboardData = await dashboardDataTask;
        var recentNotes = dashboardData[0];
        var activeHabits = dashboardData[1];
        var todaysCompletions = dashboardData[2];
        var totalNotes = dashboardData[3];
        var notesThisWeek = dashboardData[4];

        // Build today's habits with completion status
        var todaysHabits = new List<HabitResponse>();
        foreach (var habit in activeHabits)
        {
            var completedToday = todaysCompletions.Contains(habit.Id);

            // Get all entries for streak calculation
            var entries = await context.HabitEntries
                .Where(he => he.HabitId == habit.Id)
                .OrderBy(he => he.CompletedAt)
                .ToListAsync(cancellationToken);

            var currentStreak = CalculateCurrentStreak(entries, habit.Frequency);
            var completionRate = CalculateCompletionRate(entries, habit.StartDate, habit.Frequency);

            todaysHabits.Add(new HabitResponse
            {
                Id = habit.Id,
                UserId = habit.UserId,
                Name = habit.Name,
                Description = habit.Description,
                Frequency = habit.Frequency,
                StartDate = habit.StartDate,
                IsActive = habit.IsActive,
                CreatedAt = habit.CreatedAt,
                CurrentStreak = currentStreak,
                CompletionRate = completionRate,
                CompletedToday = completedToday
            });
        }

        // Calculate overall stats (data already retrieved above)

        var overallCompletionRate = todaysHabits.Any()
            ? todaysHabits.Average(h => h.CompletionRate)
            : 0;

        var habitsWithStreaks = todaysHabits.Where(h => h.CurrentStreak > 0).ToList();
        var longestStreakHabit = habitsWithStreaks
            .OrderByDescending(h => h.CurrentStreak)
            .FirstOrDefault();

        var stats = new DashboardStatsResponse
        {
            TotalActiveHabits = activeHabits.Count,
            HabitsCompletedToday = todaysCompletions.Count,
            OverallCompletionRate = overallCompletionRate,
            TotalNotes = totalNotes,
            NotesCreatedThisWeek = notesThisWeek,
            CurrentStreakCount = habitsWithStreaks.Count,
            LongestStreakHabit = longestStreakHabit?.Name ?? string.Empty,
            LongestStreakDays = longestStreakHabit?.CurrentStreak ?? 0
        };

        var response = new DashboardResponse
        {
            RecentNotes = recentNotes,
            TodaysHabits = todaysHabits.OrderBy(h => h.Name).ToList(),
            OverallStats = stats
        };

        return response;
    }

    private static int CalculateCurrentStreak(List<Domain.Habits.HabitEntry> entries, Domain.Habits.HabitFrequency frequency)
    {
        if (!entries.Any())
            return 0;

        var today = DateTime.UtcNow.Date;
        var streak = 0;
        var currentDate = today;

        if (frequency == Domain.Habits.HabitFrequency.Daily)
        {
            while (entries.Any(e => e.CompletedAt.Date == currentDate))
            {
                streak++;
                currentDate = currentDate.AddDays(-1);
            }
        }
        else if (frequency == Domain.Habits.HabitFrequency.Weekly)
        {
            var startOfWeek = today.AddDays(-(int)today.DayOfWeek);
            currentDate = startOfWeek;

            while (entries.Any(e => e.CompletedAt.Date >= currentDate && e.CompletedAt.Date < currentDate.AddDays(7)))
            {
                streak++;
                currentDate = currentDate.AddDays(-7);
            }
        }
        else if (frequency == Domain.Habits.HabitFrequency.Monthly)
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

    private static double CalculateCompletionRate(List<Domain.Habits.HabitEntry> entries, DateTime startDate, Domain.Habits.HabitFrequency frequency)
    {
        var today = DateTime.UtcNow.Date;
        var daysSinceStart = (today - startDate.Date).Days + 1;

        if (daysSinceStart <= 0)
            return 0;

        int expectedCompletions = frequency switch
        {
            Domain.Habits.HabitFrequency.Daily => daysSinceStart,
            Domain.Habits.HabitFrequency.Weekly => (daysSinceStart / 7) + (daysSinceStart % 7 > 0 ? 1 : 0),
            Domain.Habits.HabitFrequency.Monthly => (daysSinceStart / 30) + (daysSinceStart % 30 > 0 ? 1 : 0),
            _ => 1
        };

        return expectedCompletions > 0 ? Math.Min(1.0, (double)entries.Count / expectedCompletions) : 0;
    }
}
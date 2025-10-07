using Application.Abstractions.Authentication;
using Application.Abstractions.Data;
using Application.Abstractions.Messaging;
using Domain.Users;
using Microsoft.EntityFrameworkCore;
using SharedKernel;

namespace Application.Habits.Get;

internal sealed class GetHabitsQueryHandler(IApplicationDbContext context, IUserContext userContext)
    : IQueryHandler<GetHabitsQuery, List<HabitResponse>>
{
    public async Task<Result<List<HabitResponse>>> Handle(GetHabitsQuery query, CancellationToken cancellationToken)
    {
        if (query.UserId != userContext.UserId)
        {
            return Result.Failure<List<HabitResponse>>(UserErrors.Unauthorized());
        }

        var habitsQuery = context.Habits
            .Where(h => h.UserId == query.UserId);

        if (query.ActiveOnly)
        {
            habitsQuery = habitsQuery.Where(h => h.IsActive);
        }

        var habits = await habitsQuery
            .OrderBy(h => h.Name)
            .ToListAsync(cancellationToken);

        var habitResponses = new List<HabitResponse>();
        var today = DateTime.UtcNow.Date;

        foreach (var habit in habits)
        {
            // Get all entries for this habit
            var entries = await context.HabitEntries
                .Where(he => he.HabitId == habit.Id)
                .OrderBy(he => he.CompletedAt)
                .ToListAsync(cancellationToken);

            // Calculate current streak
            int currentStreak = CalculateCurrentStreak(entries, habit.Frequency);

            // Calculate completion rate
            double completionRate = CalculateCompletionRate(entries, habit.StartDate, habit.Frequency);

            // Check if completed today
            bool completedToday = entries.Any(e => e.CompletedAt.Date == today);

            habitResponses.Add(new HabitResponse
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

        return habitResponses;
    }

    private static int CalculateCurrentStreak(List<Domain.Habits.HabitEntry> entries, Domain.Habits.HabitFrequency frequency)
    {
        if (!entries.Any())
            return 0;

        var today = DateTime.UtcNow.Date;
        var streak = 0;
        var currentDate = today;

        // For daily habits, check consecutive days
        if (frequency == Domain.Habits.HabitFrequency.Daily)
        {
            while (entries.Any(e => e.CompletedAt.Date == currentDate))
            {
                streak++;
                currentDate = currentDate.AddDays(-1);
            }
        }
        // For weekly habits, check consecutive weeks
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
        // For monthly habits, check consecutive months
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

        int expectedCompletions;
        int actualCompletions = entries.Count;

        // Calculate expected completions based on frequency
        switch (frequency)
        {
            case Domain.Habits.HabitFrequency.Daily:
                expectedCompletions = daysSinceStart;
                break;
            case Domain.Habits.HabitFrequency.Weekly:
                expectedCompletions = (daysSinceStart / 7) + (daysSinceStart % 7 > 0 ? 1 : 0);
                break;
            case Domain.Habits.HabitFrequency.Monthly:
                expectedCompletions = (daysSinceStart / 30) + (daysSinceStart % 30 > 0 ? 1 : 0);
                break;
            default:
                expectedCompletions = 1;
                break;
        }

        return expectedCompletions > 0 ? Math.Min(1.0, (double)actualCompletions / expectedCompletions) : 0;
    }
}
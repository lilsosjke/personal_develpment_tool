using System.Text.Json;
using Domain.Habits;

namespace Web.Api.IntegrationTests.Endpoints;

public class DashboardEndpointsTests : IntegrationTestBase
{
    public DashboardEndpointsTests(WebApplicationFactory<Program> factory) : base(factory)
    {
    }

    [Fact]
    public async Task GET_Dashboard_Should_Return_Aggregated_User_Data()
    {
        // Arrange
        var token = await GetAuthTokenAsync();
        SetAuthorizationHeader(token);
        var userId = await GetCurrentUserIdAsync();

        // Create test notes
        var note1 = Domain.Notes.Note.Create(userId, "Recent Note 1", "Content 1", "Personal", new List<string>());
        var note2 = Domain.Notes.Note.Create(userId, "Recent Note 2", "Content 2", "Work", new List<string>());
        DbContext.Notes.AddRange(note1, note2);

        // Create test habits
        var habit1 = Habit.Create(userId, "Daily Exercise", "30 minutes", HabitFrequency.Daily);
        var habit2 = Habit.Create(userId, "Weekly Reading", "1 hour", HabitFrequency.Weekly);
        DbContext.Habits.AddRange(habit1, habit2);

        // Create habit entries
        var entry1 = HabitEntry.Create(habit1.Id, userId, "Completed exercise");
        entry1.CompletedAt = DateTime.UtcNow.Date;
        var entry2 = HabitEntry.Create(habit1.Id, userId, "Yesterday's exercise");
        entry2.CompletedAt = DateTime.UtcNow.Date.AddDays(-1);
        DbContext.HabitEntries.AddRange(entry1, entry2);

        await DbContext.SaveChangesAsync();

        // Act
        var response = await Client.GetAsync($"/dashboard?userId={userId}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);

        var content = await response.Content.ReadAsStringAsync();
        var dashboard = JsonSerializer.Deserialize<JsonElement>(content);

        // Verify recent notes
        var recentNotes = dashboard.GetProperty("recentNotes").EnumerateArray().ToList();
        recentNotes.Count.ShouldBeLessThanOrEqualTo(5); // Should return max 5 recent notes
        recentNotes.ShouldAllBe(note => note.GetProperty("title").GetString()!.StartsWith("Recent Note"));

        // Verify today's habits
        var todaysHabits = dashboard.GetProperty("todaysHabits").EnumerateArray().ToList();
        todaysHabits.Count.ShouldBe(2);

        // Verify overall stats
        var overallStats = dashboard.GetProperty("overallStats");
        overallStats.GetProperty("totalActiveHabits").GetInt32().ShouldBe(2);
        overallStats.GetProperty("habitsCompletedToday").GetInt32().ShouldBe(1);
        overallStats.GetProperty("totalNotes").GetInt32().ShouldBe(2);
        overallStats.GetProperty("currentStreakCount").GetInt32().ShouldBeGreaterThanOrEqualTo(0);
    }

    [Fact]
    public async Task GET_Dashboard_With_No_Data_Should_Return_Empty_Dashboard()
    {
        // Arrange
        var token = await GetAuthTokenAsync();
        SetAuthorizationHeader(token);
        var userId = await GetCurrentUserIdAsync();

        // Act
        var response = await Client.GetAsync($"/dashboard?userId={userId}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);

        var content = await response.Content.ReadAsStringAsync();
        var dashboard = JsonSerializer.Deserialize<JsonElement>(content);

        // Verify empty dashboard
        var recentNotes = dashboard.GetProperty("recentNotes").EnumerateArray().ToList();
        recentNotes.Count.ShouldBe(0);

        var todaysHabits = dashboard.GetProperty("todaysHabits").EnumerateArray().ToList();
        todaysHabits.Count.ShouldBe(0);

        var overallStats = dashboard.GetProperty("overallStats");
        overallStats.GetProperty("totalActiveHabits").GetInt32().ShouldBe(0);
        overallStats.GetProperty("habitsCompletedToday").GetInt32().ShouldBe(0);
        overallStats.GetProperty("totalNotes").GetInt32().ShouldBe(0);
    }

    [Fact]
    public async Task GET_Dashboard_Should_Show_Completion_Status()
    {
        // Arrange
        var token = await GetAuthTokenAsync();
        SetAuthorizationHeader(token);
        var userId = await GetCurrentUserIdAsync();

        // Create habits - one completed today, one not
        var completedHabit = Habit.Create(userId, "Completed Habit", "Description", HabitFrequency.Daily);
        var pendingHabit = Habit.Create(userId, "Pending Habit", "Description", HabitFrequency.Daily);
        DbContext.Habits.AddRange(completedHabit, pendingHabit);

        // Complete one habit today
        var todayEntry = HabitEntry.Create(completedHabit.Id, userId, "Completed today");
        todayEntry.CompletedAt = DateTime.UtcNow.Date;
        DbContext.HabitEntries.Add(todayEntry);

        await DbContext.SaveChangesAsync();

        // Act
        var response = await Client.GetAsync($"/dashboard?userId={userId}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);

        var content = await response.Content.ReadAsStringAsync();
        var dashboard = JsonSerializer.Deserialize<JsonElement>(content);

        var todaysHabits = dashboard.GetProperty("todaysHabits").EnumerateArray().ToList();
        todaysHabits.Count.ShouldBe(2);

        // Find the completed and pending habits
        var completedHabitResponse = todaysHabits.First(h => h.GetProperty("name").GetString() == "Completed Habit");
        var pendingHabitResponse = todaysHabits.First(h => h.GetProperty("name").GetString() == "Pending Habit");

        completedHabitResponse.GetProperty("completedToday").GetBoolean().ShouldBeTrue();
        pendingHabitResponse.GetProperty("completedToday").GetBoolean().ShouldBeFalse();

        // Verify overall stats reflect completion
        var overallStats = dashboard.GetProperty("overallStats");
        overallStats.GetProperty("habitsCompletedToday").GetInt32().ShouldBe(1);
    }

    [Fact]
    public async Task GET_Dashboard_Without_Authentication_Should_Return_Unauthorized()
    {
        // Act
        var response = await Client.GetAsync($"/dashboard?userId={Guid.NewGuid()}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task GET_Dashboard_For_Different_User_Should_Return_Unauthorized()
    {
        // Arrange
        var token = await GetAuthTokenAsync();
        SetAuthorizationHeader(token);
        var differentUserId = Guid.NewGuid();

        // Act
        var response = await Client.GetAsync($"/dashboard?userId={differentUserId}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest); // Should fail due to authorization check in handler
    }

    [Fact]
    public async Task GET_Dashboard_Should_Calculate_Streaks_Correctly()
    {
        // Arrange
        var token = await GetAuthTokenAsync();
        SetAuthorizationHeader(token);
        var userId = await GetCurrentUserIdAsync();

        // Create a habit with a streak
        var habit = Habit.Create(userId, "Streak Habit", "Description", HabitFrequency.Daily);
        DbContext.Habits.Add(habit);

        // Create entries for consecutive days
        var today = DateTime.UtcNow.Date;
        for (int i = 0; i < 3; i++)
        {
            var entry = HabitEntry.Create(habit.Id, userId, $"Day {i + 1}");
            entry.CompletedAt = today.AddDays(-i);
            DbContext.HabitEntries.Add(entry);
        }

        await DbContext.SaveChangesAsync();

        // Act
        var response = await Client.GetAsync($"/dashboard?userId={userId}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);

        var content = await response.Content.ReadAsStringAsync();
        var dashboard = JsonSerializer.Deserialize<JsonElement>(content);

        var todaysHabits = dashboard.GetProperty("todaysHabits").EnumerateArray().ToList();
        var streakHabit = todaysHabits.First();

        streakHabit.GetProperty("currentStreak").GetInt32().ShouldBeGreaterThan(0);

        var overallStats = dashboard.GetProperty("overallStats");
        overallStats.GetProperty("currentStreakCount").GetInt32().ShouldBe(1);
        overallStats.GetProperty("longestStreakHabit").GetString().ShouldBe("Streak Habit");
        overallStats.GetProperty("longestStreakDays").GetInt32().ShouldBeGreaterThan(0);
    }
}
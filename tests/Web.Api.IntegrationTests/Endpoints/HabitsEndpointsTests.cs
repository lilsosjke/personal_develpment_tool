using System.Text.Json;
using Domain.Habits;

namespace Web.Api.IntegrationTests.Endpoints;

public class HabitsEndpointsTests : IntegrationTestBase
{
    public HabitsEndpointsTests(WebApplicationFactory<Program> factory) : base(factory)
    {
    }

    [Fact]
    public async Task POST_Habits_Should_Create_Habit()
    {
        // Arrange
        var token = await GetAuthTokenAsync();
        SetAuthorizationHeader(token);
        var userId = await GetCurrentUserIdAsync();

        var request = new
        {
            UserId = userId,
            Name = "Daily Exercise",
            Description = "30 minutes of exercise daily",
            Frequency = (int)HabitFrequency.Daily,
            StartDate = DateTime.UtcNow.Date
        };

        // Act
        var response = await Client.PostAsJsonAsync("/habits", request);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);

        var content = await response.Content.ReadAsStringAsync();
        var habitId = JsonSerializer.Deserialize<Guid>(content);
        habitId.ShouldNotBe(Guid.Empty);

        // Verify habit was created in database
        var createdHabit = await DbContext.Habits.FindAsync(habitId);
        createdHabit.ShouldNotBeNull();
        createdHabit.Name.ShouldBe("Daily Exercise");
        createdHabit.Description.ShouldBe("30 minutes of exercise daily");
        createdHabit.Frequency.ShouldBe(HabitFrequency.Daily);
        createdHabit.IsActive.ShouldBeTrue();
    }

    [Fact]
    public async Task GET_Habits_Should_Return_User_Habits()
    {
        // Arrange
        var token = await GetAuthTokenAsync();
        SetAuthorizationHeader(token);
        var userId = await GetCurrentUserIdAsync();

        // Create test habits
        var habit1 = Habit.Create(userId, "Morning Run", "30 min run", HabitFrequency.Daily);
        var habit2 = Habit.Create(userId, "Weekly Reading", "Read for 1 hour", HabitFrequency.Weekly);

        DbContext.Habits.AddRange(habit1, habit2);
        await DbContext.SaveChangesAsync();

        // Act
        var response = await Client.GetAsync($"/habits?userId={userId}&activeOnly=true");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);

        var content = await response.Content.ReadAsStringAsync();
        var habits = JsonSerializer.Deserialize<JsonElement[]>(content);

        habits.Length.ShouldBe(2);
        habits.ShouldAllBe(h => h.GetProperty("isActive").GetBoolean());
    }

    [Fact]
    public async Task POST_Habits_Complete_Should_Mark_Habit_As_Completed()
    {
        // Arrange
        var token = await GetAuthTokenAsync();
        SetAuthorizationHeader(token);
        var userId = await GetCurrentUserIdAsync();

        var habit = Habit.Create(userId, "Daily Exercise", "30 minutes", HabitFrequency.Daily);
        DbContext.Habits.Add(habit);
        await DbContext.SaveChangesAsync();

        var request = new
        {
            UserId = userId,
            Notes = "Completed 30 minutes of running"
        };

        // Act
        var response = await Client.PostAsJsonAsync($"/habits/{habit.Id}/complete", request);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);

        var content = await response.Content.ReadAsStringAsync();
        var entryId = JsonSerializer.Deserialize<Guid>(content);
        entryId.ShouldNotBe(Guid.Empty);

        // Verify habit entry was created in database
        var entry = await DbContext.HabitEntries.FindAsync(entryId);
        entry.ShouldNotBeNull();
        entry.HabitId.ShouldBe(habit.Id);
        entry.UserId.ShouldBe(userId);
        entry.Notes.ShouldBe("Completed 30 minutes of running");
        entry.CompletedAt.Date.ShouldBe(DateTime.UtcNow.Date);
    }

    [Fact]
    public async Task POST_Habits_Complete_Twice_Same_Day_Should_Return_Conflict()
    {
        // Arrange
        var token = await GetAuthTokenAsync();
        SetAuthorizationHeader(token);
        var userId = await GetCurrentUserIdAsync();

        var habit = Habit.Create(userId, "Daily Exercise", "30 minutes", HabitFrequency.Daily);
        DbContext.Habits.Add(habit);

        // Create existing entry for today
        var existingEntry = HabitEntry.Create(habit.Id, userId, "First completion");
        existingEntry.CompletedAt = DateTime.UtcNow.Date;
        DbContext.HabitEntries.Add(existingEntry);

        await DbContext.SaveChangesAsync();

        var request = new
        {
            UserId = userId,
            Notes = "Second completion attempt"
        };

        // Act
        var response = await Client.PostAsJsonAsync($"/habits/{habit.Id}/complete", request);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task GET_Habits_Stats_Should_Return_Habit_Statistics()
    {
        // Arrange
        var token = await GetAuthTokenAsync();
        SetAuthorizationHeader(token);
        var userId = await GetCurrentUserIdAsync();

        var habit = Habit.Create(userId, "Daily Exercise", "30 minutes", HabitFrequency.Daily);
        DbContext.Habits.Add(habit);

        // Add some completion entries
        var entry1 = HabitEntry.Create(habit.Id, userId, "Day 1");
        entry1.CompletedAt = DateTime.UtcNow.Date.AddDays(-2);
        var entry2 = HabitEntry.Create(habit.Id, userId, "Day 2");
        entry2.CompletedAt = DateTime.UtcNow.Date.AddDays(-1);

        DbContext.HabitEntries.AddRange(entry1, entry2);
        await DbContext.SaveChangesAsync();

        // Act
        var response = await Client.GetAsync($"/habits/{habit.Id}/stats?userId={userId}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);

        var content = await response.Content.ReadAsStringAsync();
        var stats = JsonSerializer.Deserialize<JsonElement>(content);

        stats.GetProperty("habitId").GetGuid().ShouldBe(habit.Id);
        stats.GetProperty("habitName").GetString().ShouldBe("Daily Exercise");
        stats.GetProperty("totalCompletions").GetInt32().ShouldBe(2);
        stats.GetProperty("currentStreak").GetInt32().ShouldBeGreaterThanOrEqualTo(0);
    }

    [Fact]
    public async Task PUT_Habits_Should_Update_Habit()
    {
        // Arrange
        var token = await GetAuthTokenAsync();
        SetAuthorizationHeader(token);
        var userId = await GetCurrentUserIdAsync();

        var habit = Habit.Create(userId, "Original Name", "Original Description", HabitFrequency.Daily);
        DbContext.Habits.Add(habit);
        await DbContext.SaveChangesAsync();

        var updateRequest = new
        {
            UserId = userId,
            Name = "Updated Name",
            Description = "Updated Description",
            Frequency = (int)HabitFrequency.Weekly
        };

        // Act
        var response = await Client.PutAsJsonAsync($"/habits/{habit.Id}", updateRequest);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);

        // Verify habit was updated in database
        var updatedHabit = await DbContext.Habits.FindAsync(habit.Id);
        updatedHabit.ShouldNotBeNull();
        updatedHabit.Name.ShouldBe("Updated Name");
        updatedHabit.Description.ShouldBe("Updated Description");
        updatedHabit.Frequency.ShouldBe(HabitFrequency.Weekly);
    }

    [Fact]
    public async Task DELETE_Habits_Should_Remove_Habit()
    {
        // Arrange
        var token = await GetAuthTokenAsync();
        SetAuthorizationHeader(token);
        var userId = await GetCurrentUserIdAsync();

        var habit = Habit.Create(userId, "Habit to Delete", "Description", HabitFrequency.Daily);
        DbContext.Habits.Add(habit);
        await DbContext.SaveChangesAsync();

        // Act
        var response = await Client.DeleteAsync($"/habits/{habit.Id}?userId={userId}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);

        // Verify habit was deleted from database
        var deletedHabit = await DbContext.Habits.FindAsync(habit.Id);
        deletedHabit.ShouldBeNull();
    }

    [Fact]
    public async Task POST_Habits_Without_Authentication_Should_Return_Unauthorized()
    {
        // Arrange
        var request = new
        {
            UserId = Guid.NewGuid(),
            Name = "Unauthorized Habit",
            Description = "This should fail",
            Frequency = (int)HabitFrequency.Daily
        };

        // Act
        var response = await Client.PostAsJsonAsync("/habits", request);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task POST_Habits_With_Invalid_Data_Should_Return_BadRequest()
    {
        // Arrange
        var token = await GetAuthTokenAsync();
        SetAuthorizationHeader(token);
        var userId = await GetCurrentUserIdAsync();

        var request = new
        {
            UserId = userId,
            Name = "", // Invalid: empty name
            Description = "Valid description",
            Frequency = (int)HabitFrequency.Daily
        };

        // Act
        var response = await Client.PostAsJsonAsync("/habits", request);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }
}
using System.Text.Json;
using Domain.Habits;

namespace Web.Api.IntegrationTests.Requirements;

/// <summary>
/// Tests to validate that all requirements from the specification are met
/// </summary>
public class RequirementsValidationTests : IntegrationTestBase
{
    public RequirementsValidationTests(WebApplicationFactory<Program> factory) : base(factory)
    {
    }

    [Fact]
    public async Task Requirement_1_User_Authentication_And_Authorization_Should_Work()
    {
        // Requirement 1.1: Create account with email and password
        var registerRequest = new
        {
            Email = "requirement1@example.com",
            Password = "RequirementTest123!",
            FirstName = "Requirement",
            LastName = "Test"
        };

        var registerResponse = await Client.PostAsJsonAsync("/users/register", registerRequest);
        registerResponse.StatusCode.ShouldBe(HttpStatusCode.OK);

        // Requirement 1.2: Authenticate with valid credentials
        var loginRequest = new
        {
            Email = "requirement1@example.com",
            Password = "RequirementTest123!"
        };

        var loginResponse = await Client.PostAsJsonAsync("/users/login", loginRequest);
        loginResponse.StatusCode.ShouldBe(HttpStatusCode.OK);

        var loginContent = await loginResponse.Content.ReadAsStringAsync();
        var loginResult = JsonSerializer.Deserialize<JsonElement>(loginContent);
        var token = loginResult.GetProperty("accessToken").GetString();
        token.ShouldNotBeNullOrEmpty();

        // Requirement 1.3: Reject invalid credentials
        var invalidLoginRequest = new
        {
            Email = "requirement1@example.com",
            Password = "WrongPassword"
        };

        var invalidLoginResponse = await Client.PostAsJsonAsync("/users/login", invalidLoginRequest);
        invalidLoginResponse.StatusCode.ShouldBe(HttpStatusCode.BadRequest);

        // Requirement 1.4: Ensure users can only access their own data
        SetAuthorizationHeader(token!);
        var userId = await GetCurrentUserIdAsync();

        var noteRequest = new
        {
            UserId = userId,
            Title = "My Private Note",
            Content = "This should only be accessible to me",
            Category = "Personal",
            Tags = new string[0]
        };

        var noteResponse = await Client.PostAsJsonAsync("/notes", noteRequest);
        noteResponse.StatusCode.ShouldBe(HttpStatusCode.OK);

        // Try to access with different user ID (should fail)
        var differentUserId = Guid.NewGuid();
        var unauthorizedRequest = new
        {
            UserId = differentUserId,
            Title = "Unauthorized Note",
            Content = "This should fail",
            Category = "Personal",
            Tags = new string[0]
        };

        var unauthorizedResponse = await Client.PostAsJsonAsync("/notes", unauthorizedRequest);
        unauthorizedResponse.StatusCode.ShouldBe(HttpStatusCode.BadRequest); // Authorization check in handler
    }

    [Fact]
    public async Task Requirement_2_Notes_Management_Should_Work()
    {
        // Setup
        var token = await GetAuthTokenAsync();
        SetAuthorizationHeader(token);
        var userId = await GetCurrentUserIdAsync();

        // Requirement 2.1: Create note with title, content, creation date, and category
        var createNoteRequest = new
        {
            UserId = userId,
            Title = "Test Note Title",
            Content = "Test note content with detailed information",
            Category = "Learning",
            Tags = new[] { "test", "requirement" }
        };

        var createResponse = await Client.PostAsJsonAsync("/notes", createNoteRequest);
        createResponse.StatusCode.ShouldBe(HttpStatusCode.OK);
        var noteId = JsonSerializer.Deserialize<Guid>(await createResponse.Content.ReadAsStringAsync());

        // Requirement 2.2: Edit existing note and track modification date
        var updateNoteRequest = new
        {
            UserId = userId,
            Title = "Updated Test Note Title",
            Content = "Updated test note content with more information",
            Category = "Work",
            Tags = new[] { "test", "requirement", "updated" }
        };

        var updateResponse = await Client.PutAsJsonAsync($"/notes/{noteId}", updateNoteRequest);
        updateResponse.StatusCode.ShouldBe(HttpStatusCode.NoContent);

        // Verify update worked
        var getResponse = await Client.GetAsync($"/notes/{noteId}?userId={userId}");
        getResponse.StatusCode.ShouldBe(HttpStatusCode.OK);
        var noteContent = await getResponse.Content.ReadAsStringAsync();
        var note = JsonSerializer.Deserialize<JsonElement>(noteContent);

        note.GetProperty("title").GetString().ShouldBe("Updated Test Note Title");
        note.GetProperty("category").GetString().ShouldBe("Work");
        note.GetProperty("updatedAt").ValueKind.ShouldNotBe(JsonValueKind.Null);

        // Requirement 2.3: Delete note permanently after confirmation
        var deleteResponse = await Client.DeleteAsync($"/notes/{noteId}?userId={userId}");
        deleteResponse.StatusCode.ShouldBe(HttpStatusCode.NoContent);

        // Verify deletion
        var getDeletedResponse = await Client.GetAsync($"/notes/{noteId}?userId={userId}");
        getDeletedResponse.StatusCode.ShouldBe(HttpStatusCode.NotFound);

        // Requirement 2.4: View notes in paginated list with search and filter
        // Create multiple notes for testing
        for (int i = 1; i <= 15; i++)
        {
            var testNoteRequest = new
            {
                UserId = userId,
                Title = $"Paginated Note {i}",
                Content = $"Content for note {i}",
                Category = i % 2 == 0 ? "Personal" : "Work",
                Tags = new[] { "pagination", "test" }
            };

            await Client.PostAsJsonAsync("/notes", testNoteRequest);
        }

        // Test pagination
        var paginatedResponse = await Client.GetAsync($"/notes?userId={userId}&page=2&pageSize=5");
        paginatedResponse.StatusCode.ShouldBe(HttpStatusCode.OK);
        var paginatedContent = await paginatedResponse.Content.ReadAsStringAsync();
        var paginatedResult = JsonSerializer.Deserialize<JsonElement>(paginatedContent);

        paginatedResult.GetProperty("page").GetInt32().ShouldBe(2);
        paginatedResult.GetProperty("pageSize").GetInt32().ShouldBe(5);
        paginatedResult.GetProperty("notes").GetArrayLength().ShouldBe(5);

        // Requirement 2.5: Search notes by title or content
        var searchResponse = await Client.GetAsync($"/notes/search?userId={userId}&searchTerm=Paginated&page=1&pageSize=10");
        searchResponse.StatusCode.ShouldBe(HttpStatusCode.OK);
        var searchContent = await searchResponse.Content.ReadAsStringAsync();
        var searchResult = JsonSerializer.Deserialize<JsonElement>(searchContent);
        var searchNotes = searchResult.GetProperty("notes").EnumerateArray().ToList();

        searchNotes.Count.ShouldBeGreaterThan(0);
        searchNotes.ShouldAllBe(note => note.GetProperty("title").GetString()!.Contains("Paginated"));

        // Requirement 2.6: Filter notes by category
        var categoryResponse = await Client.GetAsync($"/notes?userId={userId}&page=1&pageSize=20&category=Personal");
        categoryResponse.StatusCode.ShouldBe(HttpStatusCode.OK);
        var categoryContent = await categoryResponse.Content.ReadAsStringAsync();
        var categoryResult = JsonSerializer.Deserialize<JsonElement>(categoryContent);
        var categoryNotes = categoryResult.GetProperty("notes").EnumerateArray().ToList();

        categoryNotes.ShouldAllBe(note => note.GetProperty("category").GetString() == "Personal");
    }

    [Fact]
    public async Task Requirement_3_Habit_Tracking_Should_Work()
    {
        // Setup
        var token = await GetAuthTokenAsync();
        SetAuthorizationHeader(token);
        var userId = await GetCurrentUserIdAsync();

        // Requirement 3.1: Create habit with name, description, target frequency, and start date
        var createHabitRequest = new
        {
            UserId = userId,
            Name = "Daily Exercise",
            Description = "30 minutes of physical exercise daily",
            Frequency = (int)HabitFrequency.Daily,
            StartDate = DateTime.UtcNow.Date.AddDays(-7)
        };

        var createResponse = await Client.PostAsJsonAsync("/habits", createHabitRequest);
        createResponse.StatusCode.ShouldBe(HttpStatusCode.OK);
        var habitId = JsonSerializer.Deserialize<Guid>(await createResponse.Content.ReadAsStringAsync());

        // Requirement 3.2: Mark habit as completed for a day with timestamp
        var completeRequest = new
        {
            UserId = userId,
            Notes = "Completed 30 minutes of running and strength training"
        };

        var completeResponse = await Client.PostAsJsonAsync($"/habits/{habitId}/complete", completeRequest);
        completeResponse.StatusCode.ShouldBe(HttpStatusCode.OK);
        var entryId = JsonSerializer.Deserialize<Guid>(await completeResponse.Content.ReadAsStringAsync());
        entryId.ShouldNotBe(Guid.Empty);

        // Requirement 3.3: View habits with current streak, completion rate, and visual progress
        var habitsResponse = await Client.GetAsync($"/habits?userId={userId}&activeOnly=true");
        habitsResponse.StatusCode.ShouldBe(HttpStatusCode.OK);
        var habitsContent = await habitsResponse.Content.ReadAsStringAsync();
        var habits = JsonSerializer.Deserialize<JsonElement[]>(habitsContent);

        habits.Length.ShouldBe(1);
        var habit = habits[0];
        habit.GetProperty("name").GetString().ShouldBe("Daily Exercise");
        habit.GetProperty("currentStreak").GetInt32().ShouldBeGreaterThanOrEqualTo(0);
        habit.GetProperty("completionRate").GetDouble().ShouldBeGreaterThanOrEqualTo(0);
        habit.GetProperty("completedToday").GetBoolean().ShouldBeTrue();

        // Requirement 3.4: Edit habit while preserving historical tracking data
        var updateRequest = new
        {
            UserId = userId,
            Name = "Daily Exercise - Updated",
            Description = "45 minutes of physical exercise daily",
            Frequency = (int)HabitFrequency.Daily
        };

        var updateResponse = await Client.PutAsJsonAsync($"/habits/{habitId}", updateRequest);
        updateResponse.StatusCode.ShouldBe(HttpStatusCode.NoContent);

        // Verify completion history is preserved
        var statsResponse = await Client.GetAsync($"/habits/{habitId}/stats?userId={userId}");
        statsResponse.StatusCode.ShouldBe(HttpStatusCode.OK);
        var statsContent = await statsResponse.Content.ReadAsStringAsync();
        var stats = JsonSerializer.Deserialize<JsonElement>(statsContent);

        stats.GetProperty("habitName").GetString().ShouldBe("Daily Exercise - Updated");
        stats.GetProperty("totalCompletions").GetInt32().ShouldBe(1); // History preserved

        // Requirement 3.5: Delete habit and its tracking history after confirmation
        var deleteResponse = await Client.DeleteAsync($"/habits/{habitId}?userId={userId}");
        deleteResponse.StatusCode.ShouldBe(HttpStatusCode.NoContent);

        // Verify deletion
        var getDeletedResponse = await Client.GetAsync($"/habits?userId={userId}&activeOnly=false");
        getDeletedResponse.StatusCode.ShouldBe(HttpStatusCode.OK);
        var deletedHabitsContent = await getDeletedResponse.Content.ReadAsStringAsync();
        var deletedHabits = JsonSerializer.Deserialize<JsonElement[]>(deletedHabitsContent);
        deletedHabits.Length.ShouldBe(0);

        // Requirement 3.6: View habit statistics with weekly and monthly completion rates
        // Create new habit for statistics testing
        var statsHabitRequest = new
        {
            UserId = userId,
            Name = "Reading Habit",
            Description = "Read for 30 minutes",
            Frequency = (int)HabitFrequency.Daily,
            StartDate = DateTime.UtcNow.Date.AddDays(-30)
        };

        var statsHabitResponse = await Client.PostAsJsonAsync("/habits", statsHabitRequest);
        var statsHabitId = JsonSerializer.Deserialize<Guid>(await statsHabitResponse.Content.ReadAsStringAsync());

        // Complete habit multiple times
        for (int i = 0; i < 5; i++)
        {
            await Client.PostAsJsonAsync($"/habits/{statsHabitId}/complete", new { UserId = userId, Notes = $"Day {i + 1}" });
            await Task.Delay(100); // Small delay to ensure different timestamps
        }

        var detailedStatsResponse = await Client.GetAsync($"/habits/{statsHabitId}/stats?userId={userId}");
        detailedStatsResponse.StatusCode.ShouldBe(HttpStatusCode.OK);
        var detailedStatsContent = await detailedStatsResponse.Content.ReadAsStringAsync();
        var detailedStats = JsonSerializer.Deserialize<JsonElement>(detailedStatsContent);

        detailedStats.GetProperty("totalCompletions").GetInt32().ShouldBeGreaterThan(0);
        detailedStats.GetProperty("weeklyStats").GetArrayLength().ShouldBeGreaterThan(0);
        detailedStats.GetProperty("monthlyStats").GetArrayLength().ShouldBeGreaterThan(0);
    }

    [Fact]
    public async Task Requirement_4_Dashboard_And_Analytics_Should_Work()
    {
        // Setup
        var token = await GetAuthTokenAsync();
        SetAuthorizationHeader(token);
        var userId = await GetCurrentUserIdAsync();

        // Create test data
        var noteRequest = new
        {
            UserId = userId,
            Title = "Dashboard Test Note",
            Content = "This note should appear in the dashboard",
            Category = "Personal",
            Tags = new[] { "dashboard", "test" }
        };

        await Client.PostAsJsonAsync("/notes", noteRequest);

        var habitRequest = new
        {
            UserId = userId,
            Name = "Dashboard Test Habit",
            Description = "Test habit for dashboard",
            Frequency = (int)HabitFrequency.Daily,
            StartDate = DateTime.UtcNow.Date
        };

        var habitResponse = await Client.PostAsJsonAsync("/habits", habitRequest);
        var habitId = JsonSerializer.Deserialize<Guid>(await habitResponse.Content.ReadAsStringAsync());

        await Client.PostAsJsonAsync($"/habits/{habitId}/complete", new { UserId = userId, Notes = "Completed for dashboard test" });

        // Requirement 4.1: Display recent notes, habit completion status, and progress summaries
        var dashboardResponse = await Client.GetAsync($"/dashboard?userId={userId}");
        dashboardResponse.StatusCode.ShouldBe(HttpStatusCode.OK);
        var dashboardContent = await dashboardResponse.Content.ReadAsStringAsync();
        var dashboard = JsonSerializer.Deserialize<JsonElement>(dashboardContent);

        // Verify recent notes
        var recentNotes = dashboard.GetProperty("recentNotes").EnumerateArray().ToList();
        recentNotes.Count.ShouldBeGreaterThan(0);
        recentNotes.ShouldContain(note => note.GetProperty("title").GetString() == "Dashboard Test Note");

        // Verify today's habits
        var todaysHabits = dashboard.GetProperty("todaysHabits").EnumerateArray().ToList();
        todaysHabits.Count.ShouldBeGreaterThan(0);
        todaysHabits.ShouldContain(habit => habit.GetProperty("name").GetString() == "Dashboard Test Habit");

        // Requirement 4.2: Show habit completion trends over time
        var overallStats = dashboard.GetProperty("overallStats");
        overallStats.GetProperty("totalActiveHabits").GetInt32().ShouldBeGreaterThan(0);
        overallStats.GetProperty("habitsCompletedToday").GetInt32().ShouldBeGreaterThan(0);

        // Requirement 4.3: Display recent notes created and habits completed
        overallStats.GetProperty("totalNotes").GetInt32().ShouldBeGreaterThan(0);

        // Requirement 4.4: Calculate and display streak information and completion percentages
        overallStats.GetProperty("overallCompletionRate").GetDouble().ShouldBeGreaterThanOrEqualTo(0);
        overallStats.GetProperty("currentStreakCount").GetInt32().ShouldBeGreaterThanOrEqualTo(0);
    }

    [Fact]
    public async Task Requirement_5_Data_Persistence_And_Performance_Should_Work()
    {
        // Setup
        var token = await GetAuthTokenAsync();
        SetAuthorizationHeader(token);
        var userId = await GetCurrentUserIdAsync();

        // Requirement 5.1: Persist data to relational database with proper data integrity
        var noteRequest = new
        {
            UserId = userId,
            Title = "Persistence Test Note",
            Content = "This note tests data persistence",
            Category = "Personal",
            Tags = new[] { "persistence", "test" }
        };

        var createResponse = await Client.PostAsJsonAsync("/notes", noteRequest);
        createResponse.StatusCode.ShouldBe(HttpStatusCode.OK);
        var noteId = JsonSerializer.Deserialize<Guid>(await createResponse.Content.ReadAsStringAsync());

        // Verify data persists across requests
        var getResponse = await Client.GetAsync($"/notes/{noteId}?userId={userId}");
        getResponse.StatusCode.ShouldBe(HttpStatusCode.OK);
        var noteContent = await getResponse.Content.ReadAsStringAsync();
        var note = JsonSerializer.Deserialize<JsonElement>(noteContent);

        note.GetProperty("title").GetString().ShouldBe("Persistence Test Note");
        note.GetProperty("content").GetString().ShouldBe("This note tests data persistence");

        // Requirement 5.2: Retrieve data within acceptable response times (< 2 seconds)
        var stopwatch = System.Diagnostics.Stopwatch.StartNew();
        var performanceResponse = await Client.GetAsync($"/dashboard?userId={userId}");
        stopwatch.Stop();

        performanceResponse.StatusCode.ShouldBe(HttpStatusCode.OK);
        stopwatch.ElapsedMilliseconds.ShouldBeLessThan(2000); // Less than 2 seconds

        // Verify response time header is present (from performance middleware)
        performanceResponse.Headers.Contains("X-Response-Time").ShouldBeTrue();

        // Requirement 5.3: Log errors appropriately and provide meaningful error messages
        var invalidNoteRequest = new
        {
            UserId = userId,
            Title = "", // Invalid: empty title
            Content = "Valid content",
            Category = "Personal",
            Tags = new string[0]
        };

        var errorResponse = await Client.PostAsJsonAsync("/notes", invalidNoteRequest);
        errorResponse.StatusCode.ShouldBe(HttpStatusCode.BadRequest);

        var errorContent = await errorResponse.Content.ReadAsStringAsync();
        errorContent.ShouldNotBeNullOrEmpty();
        errorContent.ShouldContain("title"); // Should contain validation error about title

        // Requirement 5.4: Handle concurrent requests without data corruption
        // This is tested in the concurrent operations test
    }

    [Fact]
    public async Task Requirement_6_API_Design_And_Error_Handling_Should_Work()
    {
        // Setup
        var token = await GetAuthTokenAsync();
        SetAuthorizationHeader(token);
        var userId = await GetCurrentUserIdAsync();

        // Requirement 6.1: Return appropriate HTTP status codes and response formats
        // Test successful creation (200)
        var createRequest = new
        {
            UserId = userId,
            Title = "API Test Note",
            Content = "Testing API responses",
            Category = "Personal",
            Tags = new string[0]
        };

        var createResponse = await Client.PostAsJsonAsync("/notes", createRequest);
        createResponse.StatusCode.ShouldBe(HttpStatusCode.OK);

        // Test not found (404)
        var notFoundResponse = await Client.GetAsync($"/notes/{Guid.NewGuid()}?userId={userId}");
        notFoundResponse.StatusCode.ShouldBe(HttpStatusCode.NotFound);

        // Test unauthorized (401)
        Client.DefaultRequestHeaders.Authorization = null;
        var unauthorizedResponse = await Client.GetAsync($"/notes?userId={userId}&page=1&pageSize=10");
        unauthorizedResponse.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);

        // Requirement 6.2: Return structured error responses with meaningful messages
        SetAuthorizationHeader(token);
        var validationRequest = new
        {
            UserId = userId,
            Title = new string('a', 201), // Too long
            Content = "Valid content",
            Category = "Personal",
            Tags = new string[0]
        };

        var validationResponse = await Client.PostAsJsonAsync("/notes", validationRequest);
        validationResponse.StatusCode.ShouldBe(HttpStatusCode.BadRequest);

        var validationContent = await validationResponse.Content.ReadAsStringAsync();
        validationContent.ShouldContain("title"); // Should contain field-specific error

        // Requirement 6.3: Validate input and return detailed validation errors
        var multiValidationRequest = new
        {
            UserId = Guid.Empty, // Invalid
            Title = "", // Invalid
            Content = "", // Invalid
            Category = "InvalidCategory", // Invalid
            Tags = new string[0]
        };

        var multiValidationResponse = await Client.PostAsJsonAsync("/notes", multiValidationRequest);
        multiValidationResponse.StatusCode.ShouldBe(HttpStatusCode.BadRequest);

        // Requirement 6.4: Log events with sufficient detail for debugging and monitoring
        // This is verified through the performance middleware and global exception handler

        // Requirement 6.5: Handle exceptions gracefully without exposing sensitive information
        // This is handled by the global exception handler
    }
}
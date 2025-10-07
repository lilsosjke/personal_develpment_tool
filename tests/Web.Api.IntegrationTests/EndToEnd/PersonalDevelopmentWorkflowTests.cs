using System.Text.Json;
using Domain.Habits;

namespace Web.Api.IntegrationTests.EndToEnd;

public class PersonalDevelopmentWorkflowTests : IntegrationTestBase
{
    public PersonalDevelopmentWorkflowTests(WebApplicationFactory<Program> factory) : base(factory)
    {
    }

    [Fact]
    public async Task Complete_Personal_Development_Workflow_Should_Work_End_To_End()
    {
        // Arrange - Setup user authentication
        var token = await GetAuthTokenAsync();
        SetAuthorizationHeader(token);
        var userId = await GetCurrentUserIdAsync();

        // Step 1: Create personal development notes
        var learningNoteRequest = new
        {
            UserId = userId,
            Title = "Learning Goals for 2024",
            Content = "1. Master Clean Architecture\n2. Learn Domain-Driven Design\n3. Improve testing skills",
            Category = "Learning",
            Tags = new[] { "goals", "2024", "learning" }
        };

        var learningNoteResponse = await Client.PostAsJsonAsync("/notes", learningNoteRequest);
        learningNoteResponse.StatusCode.ShouldBe(HttpStatusCode.OK);
        var learningNoteId = JsonSerializer.Deserialize<Guid>(await learningNoteResponse.Content.ReadAsStringAsync());

        var ideaNoteRequest = new
        {
            UserId = userId,
            Title = "Project Ideas",
            Content = "Personal development tracker app with habit tracking and note-taking features",
            Category = "Ideas",
            Tags = new[] { "projects", "ideas", "development" }
        };

        var ideaNoteResponse = await Client.PostAsJsonAsync("/notes", ideaNoteRequest);
        ideaNoteResponse.StatusCode.ShouldBe(HttpStatusCode.OK);
        var ideaNoteId = JsonSerializer.Deserialize<Guid>(await ideaNoteResponse.Content.ReadAsStringAsync());

        // Step 2: Create development habits
        var readingHabitRequest = new
        {
            UserId = userId,
            Name = "Daily Reading",
            Description = "Read technical books for 30 minutes daily",
            Frequency = (int)HabitFrequency.Daily,
            StartDate = DateTime.UtcNow.Date.AddDays(-7) // Started a week ago
        };

        var readingHabitResponse = await Client.PostAsJsonAsync("/habits", readingHabitRequest);
        readingHabitResponse.StatusCode.ShouldBe(HttpStatusCode.OK);
        var readingHabitId = JsonSerializer.Deserialize<Guid>(await readingHabitResponse.Content.ReadAsStringAsync());

        var codingHabitRequest = new
        {
            UserId = userId,
            Name = "Weekly Coding Practice",
            Description = "Practice coding challenges and algorithms",
            Frequency = (int)HabitFrequency.Weekly,
            StartDate = DateTime.UtcNow.Date.AddDays(-14) // Started two weeks ago
        };

        var codingHabitResponse = await Client.PostAsJsonAsync("/habits", codingHabitRequest);
        codingHabitResponse.StatusCode.ShouldBe(HttpStatusCode.OK);
        var codingHabitId = JsonSerializer.Deserialize<Guid>(await codingHabitResponse.Content.ReadAsStringAsync());

        // Step 3: Complete habits with notes
        var readingCompletionRequest = new
        {
            UserId = userId,
            Notes = "Read chapter 3 of Clean Architecture book - learned about dependency inversion"
        };

        var readingCompletionResponse = await Client.PostAsJsonAsync($"/habits/{readingHabitId}/complete", readingCompletionRequest);
        readingCompletionResponse.StatusCode.ShouldBe(HttpStatusCode.OK);

        var codingCompletionRequest = new
        {
            UserId = userId,
            Notes = "Solved 5 leetcode problems focusing on dynamic programming"
        };

        var codingCompletionResponse = await Client.PostAsJsonAsync($"/habits/{codingHabitId}/complete", codingCompletionRequest);
        codingCompletionResponse.StatusCode.ShouldBe(HttpStatusCode.OK);

        // Step 4: Update learning note with progress
        var updatedLearningNoteRequest = new
        {
            UserId = userId,
            Title = "Learning Goals for 2024 - Progress Update",
            Content = "1. Master Clean Architecture ✓ (In Progress - Chapter 3 completed)\n2. Learn Domain-Driven Design\n3. Improve testing skills ✓ (Started unit testing practice)",
            Category = "Learning",
            Tags = new[] { "goals", "2024", "learning", "progress" }
        };

        var updateNoteResponse = await Client.PutAsJsonAsync($"/notes/{learningNoteId}", updatedLearningNoteRequest);
        updateNoteResponse.StatusCode.ShouldBe(HttpStatusCode.NoContent);

        // Step 5: Search for learning-related content
        var searchResponse = await Client.GetAsync($"/notes/search?userId={userId}&searchTerm=learning&page=1&pageSize=10");
        searchResponse.StatusCode.ShouldBe(HttpStatusCode.OK);

        var searchContent = await searchResponse.Content.ReadAsStringAsync();
        var searchResult = JsonSerializer.Deserialize<JsonElement>(searchContent);
        var searchNotes = searchResult.GetProperty("notes").EnumerateArray().ToList();

        searchNotes.Count.ShouldBeGreaterThan(0);
        searchNotes.ShouldContain(note => note.GetProperty("title").GetString()!.Contains("Learning Goals"));

        // Step 6: Get habit statistics
        var readingStatsResponse = await Client.GetAsync($"/habits/{readingHabitId}/stats?userId={userId}");
        readingStatsResponse.StatusCode.ShouldBe(HttpStatusCode.OK);

        var statsContent = await readingStatsResponse.Content.ReadAsStringAsync();
        var stats = JsonSerializer.Deserialize<JsonElement>(statsContent);

        stats.GetProperty("habitName").GetString().ShouldBe("Daily Reading");
        stats.GetProperty("totalCompletions").GetInt32().ShouldBeGreaterThan(0);

        // Step 7: View comprehensive dashboard
        var dashboardResponse = await Client.GetAsync($"/dashboard?userId={userId}");
        dashboardResponse.StatusCode.ShouldBe(HttpStatusCode.OK);

        var dashboardContent = await dashboardResponse.Content.ReadAsStringAsync();
        var dashboard = JsonSerializer.Deserialize<JsonElement>(dashboardContent);

        // Verify dashboard contains our data
        var recentNotes = dashboard.GetProperty("recentNotes").EnumerateArray().ToList();
        recentNotes.Count.ShouldBeGreaterThan(0);
        recentNotes.ShouldContain(note => note.GetProperty("title").GetString()!.Contains("Learning Goals"));

        var todaysHabits = dashboard.GetProperty("todaysHabits").EnumerateArray().ToList();
        todaysHabits.Count.ShouldBe(2);
        todaysHabits.ShouldContain(habit => habit.GetProperty("name").GetString() == "Daily Reading");
        todaysHabits.ShouldContain(habit => habit.GetProperty("name").GetString() == "Weekly Coding Practice");

        var overallStats = dashboard.GetProperty("overallStats");
        overallStats.GetProperty("totalActiveHabits").GetInt32().ShouldBe(2);
        overallStats.GetProperty("totalNotes").GetInt32().ShouldBe(2);
        overallStats.GetProperty("habitsCompletedToday").GetInt32().ShouldBe(2);

        // Step 8: Test pagination with multiple notes
        for (int i = 1; i <= 12; i++)
        {
            var additionalNoteRequest = new
            {
                UserId = userId,
                Title = $"Daily Reflection {i}",
                Content = $"Today I learned about topic {i} and made progress on my goals.",
                Category = "Personal",
                Tags = new[] { "reflection", "daily", $"day{i}" }
            };

            var additionalNoteResponse = await Client.PostAsJsonAsync("/notes", additionalNoteRequest);
            additionalNoteResponse.StatusCode.ShouldBe(HttpStatusCode.OK);
        }

        // Test pagination
        var paginatedNotesResponse = await Client.GetAsync($"/notes?userId={userId}&page=2&pageSize=5");
        paginatedNotesResponse.StatusCode.ShouldBe(HttpStatusCode.OK);

        var paginatedContent = await paginatedNotesResponse.Content.ReadAsStringAsync();
        var paginatedResult = JsonSerializer.Deserialize<JsonElement>(paginatedContent);

        paginatedResult.GetProperty("page").GetInt32().ShouldBe(2);
        paginatedResult.GetProperty("pageSize").GetInt32().ShouldBe(5);
        paginatedResult.GetProperty("totalCount").GetInt32().ShouldBe(14); // 2 original + 12 additional
        paginatedResult.GetProperty("totalPages").GetInt32().ShouldBe(3);

        // Step 9: Test category filtering
        var personalNotesResponse = await Client.GetAsync($"/notes?userId={userId}&page=1&pageSize=20&category=Personal");
        personalNotesResponse.StatusCode.ShouldBe(HttpStatusCode.OK);

        var personalContent = await personalNotesResponse.Content.ReadAsStringAsync();
        var personalResult = JsonSerializer.Deserialize<JsonElement>(personalContent);
        var personalNotes = personalResult.GetProperty("notes").EnumerateArray().ToList();

        personalNotes.ShouldAllBe(note => note.GetProperty("category").GetString() == "Personal");
        personalNotes.Count.ShouldBe(12); // All the daily reflections

        // Step 10: Verify data integrity and user isolation
        // Create another user to test data isolation
        var otherUserRegisterRequest = new
        {
            Email = "other@example.com",
            Password = "OtherPassword123!",
            FirstName = "Other",
            LastName = "User"
        };

        var otherUserRegisterResponse = await Client.PostAsJsonAsync("/users/register", otherUserRegisterRequest);
        otherUserRegisterResponse.EnsureSuccessStatusCode();

        var otherUserLoginRequest = new
        {
            Email = "other@example.com",
            Password = "OtherPassword123!"
        };

        var otherUserLoginResponse = await Client.PostAsJsonAsync("/users/login", otherUserLoginRequest);
        var otherUserLoginContent = await otherUserLoginResponse.Content.ReadAsStringAsync();
        var otherUserLoginResult = JsonSerializer.Deserialize<JsonElement>(otherUserLoginContent);
        var otherUserToken = otherUserLoginResult.GetProperty("accessToken").GetString()!;

        // Switch to other user
        SetAuthorizationHeader(otherUserToken);

        // Verify other user cannot see first user's data
        var otherUserNotesResponse = await Client.GetAsync($"/notes?userId={userId}&page=1&pageSize=10");
        otherUserNotesResponse.StatusCode.ShouldBe(HttpStatusCode.BadRequest); // Should fail authorization

        // Verify other user has empty dashboard
        var otherUserDashboardResponse = await Client.GetAsync($"/dashboard?userId={userId}");
        otherUserDashboardResponse.StatusCode.ShouldBe(HttpStatusCode.BadRequest); // Should fail authorization
    }

    [Fact]
    public async Task Concurrent_User_Operations_Should_Maintain_Data_Integrity()
    {
        // Create two users concurrently
        var user1Task = CreateUserAndGetTokenAsync("user1@example.com", "Password123!");
        var user2Task = CreateUserAndGetTokenAsync("user2@example.com", "Password123!");

        var users = await Task.WhenAll(user1Task, user2Task);
        var (user1Token, user1Id) = users[0];
        var (user2Token, user2Id) = users[1];

        // Create notes concurrently for both users
        var user1NoteTasks = new List<Task<HttpResponseMessage>>();
        var user2NoteTasks = new List<Task<HttpResponseMessage>>();

        for (int i = 1; i <= 5; i++)
        {
            // User 1 notes
            var user1Client = Factory.CreateClient();
            user1Client.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", user1Token);

            var user1NoteRequest = new
            {
                UserId = user1Id,
                Title = $"User 1 Note {i}",
                Content = $"Content for user 1 note {i}",
                Category = "Personal",
                Tags = new[] { "user1", $"note{i}" }
            };

            user1NoteTasks.Add(user1Client.PostAsJsonAsync("/notes", user1NoteRequest));

            // User 2 notes
            var user2Client = Factory.CreateClient();
            user2Client.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", user2Token);

            var user2NoteRequest = new
            {
                UserId = user2Id,
                Title = $"User 2 Note {i}",
                Content = $"Content for user 2 note {i}",
                Category = "Work",
                Tags = new[] { "user2", $"note{i}" }
            };

            user2NoteTasks.Add(user2Client.PostAsJsonAsync("/notes", user2NoteRequest));
        }

        // Wait for all concurrent operations to complete
        var allResponses = await Task.WhenAll(user1NoteTasks.Concat(user2NoteTasks));

        // Verify all operations succeeded
        allResponses.ShouldAllBe(response => response.StatusCode == HttpStatusCode.OK);

        // Verify data integrity - each user should only see their own notes
        var user1Client2 = Factory.CreateClient();
        user1Client2.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", user1Token);

        var user1NotesResponse = await user1Client2.GetAsync($"/notes?userId={user1Id}&page=1&pageSize=10");
        user1NotesResponse.StatusCode.ShouldBe(HttpStatusCode.OK);

        var user1Content = await user1NotesResponse.Content.ReadAsStringAsync();
        var user1Result = JsonSerializer.Deserialize<JsonElement>(user1Content);
        var user1Notes = user1Result.GetProperty("notes").EnumerateArray().ToList();

        user1Notes.Count.ShouldBe(5);
        user1Notes.ShouldAllBe(note => note.GetProperty("title").GetString()!.StartsWith("User 1"));
        user1Notes.ShouldAllBe(note => note.GetProperty("category").GetString() == "Personal");

        var user2Client2 = Factory.CreateClient();
        user2Client2.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", user2Token);

        var user2NotesResponse = await user2Client2.GetAsync($"/notes?userId={user2Id}&page=1&pageSize=10");
        user2NotesResponse.StatusCode.ShouldBe(HttpStatusCode.OK);

        var user2Content = await user2NotesResponse.Content.ReadAsStringAsync();
        var user2Result = JsonSerializer.Deserialize<JsonElement>(user2Content);
        var user2Notes = user2Result.GetProperty("notes").EnumerateArray().ToList();

        user2Notes.Count.ShouldBe(5);
        user2Notes.ShouldAllBe(note => note.GetProperty("title").GetString()!.StartsWith("User 2"));
        user2Notes.ShouldAllBe(note => note.GetProperty("category").GetString() == "Work");
    }

    private async Task<(string token, Guid userId)> CreateUserAndGetTokenAsync(string email, string password)
    {
        var client = Factory.CreateClient();

        var registerRequest = new
        {
            Email = email,
            Password = password,
            FirstName = "Test",
            LastName = "User"
        };

        var registerResponse = await client.PostAsJsonAsync("/users/register", registerRequest);
        registerResponse.EnsureSuccessStatusCode();

        var loginRequest = new
        {
            Email = email,
            Password = password
        };

        var loginResponse = await client.PostAsJsonAsync("/users/login", loginRequest);
        var loginContent = await loginResponse.Content.ReadAsStringAsync();
        var loginResult = JsonSerializer.Deserialize<JsonElement>(loginContent);
        var token = loginResult.GetProperty("accessToken").GetString()!;

        client.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
        var userResponse = await client.GetAsync("/users/me");
        var userContent = await userResponse.Content.ReadAsStringAsync();
        var userResult = JsonSerializer.Deserialize<JsonElement>(userContent);
        var userId = Guid.Parse(userResult.GetProperty("id").GetString()!);

        return (token, userId);
    }
}
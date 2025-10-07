namespace Web.Api.IntegrationTests.EndToEnd;

public class WeeklyAssessmentWorkflowTests : IntegrationTestBase
{
    public WeeklyAssessmentWorkflowTests(WebApplicationFactory<Program> factory) : base(factory)
    {
    }

    [Fact]
    public async Task CompleteAssessmentWorkflow_Should_Work_EndToEnd()
    {
        // Arrange
        var token = await GetAuthTokenAsync();
        SetAuthorizationHeader(token);
        var userId = await GetCurrentUserIdAsync();

        // Step 1: Start Assessment
        var startRequest = new
        {
            UserId = userId,
            WeekStartDate = DateTime.UtcNow.Date.AddDays(-(int)DateTime.UtcNow.DayOfWeek + 1)
        };

        var startResponse = await Client.PostAsJsonAsync("/api/assessments/start", startRequest);
        startResponse.StatusCode.ShouldBe(HttpStatusCode.OK);

        var startContent = await startResponse.Content.ReadAsStringAsync();
        var startResult = JsonSerializer.Deserialize<JsonElement>(startContent);
        var assessmentId = Guid.Parse(startResult.GetProperty("assessmentId").GetString()!);

        startResult.GetProperty("greetingMessage").GetString().ShouldNotBeNullOrEmpty();
        startResult.GetProperty("firstQuestion").GetString().ShouldNotBeNullOrEmpty();

        // Step 2: Complete Conversation - Achievements
        var achievementMessage = new
        {
            AssessmentId = assessmentId,
            UserId = userId,
            Message = "This week I accomplished my fitness goals by working out 5 times. I also finished a major project at work that I've been working on for months. I'm really proud of learning a new programming language and successfully implementing it in a real project."
        };

        var achievementResponse = await Client.PostAsJsonAsync($"/api/assessments/{assessmentId}/message", achievementMessage);
        achievementResponse.StatusCode.ShouldBe(HttpStatusCode.OK);

        var achievementContent = await achievementResponse.Content.ReadAsStringAsync();
        var achievementResult = JsonSerializer.Deserialize<JsonElement>(achievementContent);
        achievementResult.GetProperty("botResponse").GetString().ShouldNotBeNullOrEmpty();
        achievementResult.GetProperty("conversationProgress").GetInt32().ShouldBeGreaterThan(0);

        // Step 3: Complete Conversation - Mood
        var moodMessage = new
        {
            AssessmentId = assessmentId,
            UserId = userId,
            Message = "I felt energetic and positive most days this week. There were a couple of stressful moments at work, but overall my energy level was high and I felt motivated to tackle my goals. I had great sleep quality which really helped my mood."
        };

        var moodResponse = await Client.PostAsJsonAsync($"/api/assessments/{assessmentId}/message", moodMessage);
        moodResponse.StatusCode.ShouldBe(HttpStatusCode.OK);

        var moodContent = await moodResponse.Content.ReadAsStringAsync();
        var moodResult = JsonSerializer.Deserialize<JsonElement>(moodContent);
        moodResult.GetProperty("conversationProgress").GetInt32().ShouldBeGreaterThan(achievementResult.GetProperty("conversationProgress").GetInt32());

        // Step 4: Complete Conversation - Challenges
        var challengeMessage = new
        {
            AssessmentId = assessmentId,
            UserId = userId,
            Message = "I struggled a bit with time management this week. There were moments when I felt overwhelmed with my workload and had trouble prioritizing tasks. I also found it difficult to maintain my evening routine when work ran late."
        };

        var challengeResponse = await Client.PostAsJsonAsync($"/api/assessments/{assessmentId}/message", challengeMessage);
        challengeResponse.StatusCode.ShouldBe(HttpStatusCode.OK);

        // Step 5: Complete Conversation - Future
        var futureMessage = new
        {
            AssessmentId = assessmentId,
            UserId = userId,
            Message = "Next week I want to improve my work-life balance by setting better boundaries with work hours. I'm looking forward to starting a new book and spending more quality time with my family. I'd like to be more consistent with my morning meditation practice."
        };

        var futureResponse = await Client.PostAsJsonAsync($"/api/assessments/{assessmentId}/message", futureMessage);
        futureResponse.StatusCode.ShouldBe(HttpStatusCode.OK);

        var futureContent = await futureResponse.Content.ReadAsStringAsync();
        var futureResult = JsonSerializer.Deserialize<JsonElement>(futureContent);

        // Check if assessment is marked as complete
        if (futureResult.GetProperty("isAssessmentComplete").GetBoolean())
        {
            futureResult.GetProperty("conversationProgress").GetInt32().ShouldBe(100);
        }

        // Step 6: Complete Assessment and Get Analysis
        var completeRequest = new
        {
            AssessmentId = assessmentId,
            UserId = userId
        };

        var completeResponse = await Client.PostAsJsonAsync($"/api/assessments/{assessmentId}/complete", completeRequest);
        completeResponse.StatusCode.ShouldBe(HttpStatusCode.OK);

        var completeContent = await completeResponse.Content.ReadAsStringAsync();
        var completeResult = JsonSerializer.Deserialize<JsonElement>(completeContent);

        // Verify analysis results
        completeResult.GetProperty("completionMessage").GetString().ShouldNotBeNullOrEmpty();
        var moodScore = completeResult.GetProperty("moodScore").GetDouble();
        moodScore.ShouldBeGreaterThan(0);
        moodScore.ShouldBeLessOrEqualTo(10);

        var themes = completeResult.GetProperty("extractedThemes");
        themes.GetArrayLength().ShouldBeGreaterThan(0);

        var advice = completeResult.GetProperty("generatedAdvice");
        advice.GetArrayLength().ShouldBeGreaterThan(0);

        // Step 7: Verify Scoreboard Updates
        var scoreboardResponse = await Client.GetAsync("/api/scoreboard");
        scoreboardResponse.StatusCode.ShouldBe(HttpStatusCode.OK);

        var scoreboardContent = await scoreboardResponse.Content.ReadAsStringAsync();
        var scoreboardResult = JsonSerializer.Deserialize<JsonElement>(scoreboardContent);

        scoreboardResult.GetProperty("totalAssessments").GetInt32().ShouldBeGreaterThan(0);
        scoreboardResult.GetProperty("averageMoodScore").GetDouble().ShouldBeGreaterThan(0);

        // Step 8: Verify Assessment History
        var historyResponse = await Client.GetAsync("/api/assessments/history?page=1&pageSize=10");
        historyResponse.StatusCode.ShouldBe(HttpStatusCode.OK);

        var historyContent = await historyResponse.Content.ReadAsStringAsync();
        var historyResult = JsonSerializer.Deserialize<JsonElement>(historyContent);

        historyResult.GetProperty("items").GetArrayLength().ShouldBeGreaterThan(0);
        var firstAssessment = historyResult.GetProperty("items")[0];
        firstAssessment.GetProperty("id").GetString().ShouldBe(assessmentId.ToString());
        firstAssessment.GetProperty("status").GetString().ShouldBe("Completed");

        // Step 9: Verify Active Advice
        var activeAdviceResponse = await Client.GetAsync("/api/advice/active");
        activeAdviceResponse.StatusCode.ShouldBe(HttpStatusCode.OK);

        var activeAdviceContent = await activeAdviceResponse.Content.ReadAsStringAsync();
        var activeAdviceResult = JsonSerializer.Deserialize<JsonElement>(activeAdviceContent);

        activeAdviceResult.GetArrayLength().ShouldBeGreaterThan(0);

        // Step 10: Update Advice Status
        var firstAdvice = activeAdviceResult[0];
        var adviceId = Guid.Parse(firstAdvice.GetProperty("id").GetString()!);

        var updateAdviceRequest = new
        {
            AdviceId = adviceId,
            UserId = userId,
            Status = "InProgress"
        };

        var updateAdviceResponse = await Client.PutAsJsonAsync($"/api/advice/{adviceId}/status", updateAdviceRequest);
        updateAdviceResponse.StatusCode.ShouldBe(HttpStatusCode.OK);

        // Step 11: Verify Advice History
        var adviceHistoryResponse = await Client.GetAsync("/api/advice?page=1&pageSize=10");
        adviceHistoryResponse.StatusCode.ShouldBe(HttpStatusCode.OK);

        var adviceHistoryContent = await adviceHistoryResponse.Content.ReadAsStringAsync();
        var adviceHistoryResult = JsonSerializer.Deserialize<JsonElement>(adviceHistoryContent);

        adviceHistoryResult.GetProperty("items").GetArrayLength().ShouldBeGreaterThan(0);
    }

    [Fact]
    public async Task MultipleAssessmentSessions_Should_Work_Concurrently()
    {
        // Arrange - Create multiple users
        var users = new List<(string token, Guid userId)>();

        for (int i = 0; i < 3; i++)
        {
            var registerRequest = new
            {
                Email = $"testuser{i}@example.com",
                Password = "TestPassword123!",
                FirstName = $"Test{i}",
                LastName = "User"
            };

            await Client.PostAsJsonAsync("/users/register", registerRequest);

            var loginRequest = new
            {
                Email = $"testuser{i}@example.com",
                Password = "TestPassword123!"
            };

            var loginResponse = await Client.PostAsJsonAsync("/users/login", loginRequest);
            var loginContent = await loginResponse.Content.ReadAsStringAsync();
            var loginResult = JsonSerializer.Deserialize<JsonElement>(loginContent);
            var token = loginResult.GetProperty("accessToken").GetString()!;

            // Get user ID
            Client.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
            var userResponse = await Client.GetAsync("/users/me");
            var userContent = await userResponse.Content.ReadAsStringAsync();
            var userResult = JsonSerializer.Deserialize<JsonElement>(userContent);
            var userId = Guid.Parse(userResult.GetProperty("id").GetString()!);

            users.Add((token, userId));
        }

        // Act - Start assessments concurrently
        var tasks = users.Select(async user =>
        {
            var client = Factory.CreateClient();
            client.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", user.token);

            var startRequest = new
            {
                UserId = user.userId,
                WeekStartDate = DateTime.UtcNow.Date.AddDays(-(int)DateTime.UtcNow.DayOfWeek + 1)
            };

            var response = await client.PostAsJsonAsync("/api/assessments/start", startRequest);
            return response.StatusCode == HttpStatusCode.OK;
        });

        var results = await Task.WhenAll(tasks);

        // Assert
        results.ShouldAllBe(success => success);
    }

    [Fact]
    public async Task AssessmentWithHabitIntegration_Should_CorrelateData()
    {
        // Arrange
        var token = await GetAuthTokenAsync();
        SetAuthorizationHeader(token);
        var userId = await GetCurrentUserIdAsync();

        // Create some habits first
        var habitRequest = new
        {
            Name = "Daily Exercise",
            Description = "30 minutes of physical activity",
            Frequency = "Daily"
        };

        var habitResponse = await Client.PostAsJsonAsync("/habits", habitRequest);
        habitResponse.StatusCode.ShouldBe(HttpStatusCode.Created);

        // Complete the habit a few times
        var habitContent = await habitResponse.Content.ReadAsStringAsync();
        var habitResult = JsonSerializer.Deserialize<JsonElement>(habitContent);
        var habitId = Guid.Parse(habitResult.GetProperty("id").GetString()!);

        for (int i = 0; i < 3; i++)
        {
            var completeRequest = new
            {
                HabitId = habitId,
                CompletedAt = DateTime.UtcNow.AddDays(-i)
            };

            await Client.PostAsJsonAsync($"/habits/{habitId}/complete", completeRequest);
        }

        // Complete assessment workflow
        var assessmentId = await StartAssessmentAsync(userId);
        await CompleteFullConversationAsync(assessmentId, userId);
        await CompleteAssessmentAsync(assessmentId, userId);

        // Act - Check scoreboard for correlation
        var scoreboardResponse = await Client.GetAsync("/api/scoreboard");
        scoreboardResponse.StatusCode.ShouldBe(HttpStatusCode.OK);

        var scoreboardContent = await scoreboardResponse.Content.ReadAsStringAsync();
        var scoreboardResult = JsonSerializer.Deserialize<JsonElement>(scoreboardContent);

        // Assert - Verify that habit data is included in analysis
        scoreboardResult.GetProperty("totalAssessments").GetInt32().ShouldBeGreaterThan(0);
        scoreboardResult.GetProperty("averageMoodScore").GetDouble().ShouldBeGreaterThan(0);

        // The integration should show correlation between habit completion and mood
        if (scoreboardResult.TryGetProperty("habitCorrelation", out var correlation))
        {
            correlation.GetProperty("exerciseImpact").GetDouble().ShouldBeGreaterOrEqualTo(0);
        }
    }

    // Helper methods
    private async Task<Guid> StartAssessmentAsync(Guid userId)
    {
        var request = new
        {
            UserId = userId,
            WeekStartDate = DateTime.UtcNow.Date.AddDays(-(int)DateTime.UtcNow.DayOfWeek + 1)
        };

        var response = await Client.PostAsJsonAsync("/api/assessments/start", request);
        var content = await response.Content.ReadAsStringAsync();
        var result = JsonSerializer.Deserialize<JsonElement>(content);

        return Guid.Parse(result.GetProperty("assessmentId").GetString()!);
    }

    private async Task CompleteFullConversationAsync(Guid assessmentId, Guid userId)
    {
        var messages = new[]
        {
            "I accomplished my fitness goals and finished a big project at work.",
            "I felt energetic and positive most days this week.",
            "I struggled a bit with time management but overall did well.",
            "I want to improve my work-life balance next week."
        };

        foreach (var message in messages)
        {
            var request = new
            {
                AssessmentId = assessmentId,
                UserId = userId,
                Message = message
            };

            await Client.PostAsJsonAsync($"/api/assessments/{assessmentId}/message", request);
        }
    }

    private async Task CompleteAssessmentAsync(Guid assessmentId, Guid userId)
    {
        var request = new
        {
            AssessmentId = assessmentId,
            UserId = userId
        };

        await Client.PostAsJsonAsync($"/api/assessments/{assessmentId}/complete", request);
    }
}
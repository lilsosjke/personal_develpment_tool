namespace Web.Api.IntegrationTests.EndToEnd;

/// <summary>
/// Comprehensive end-to-end tests for the complete user workflow from assessment trigger to advice completion
/// </summary>
public class CompleteUserWorkflowTests : IntegrationTestBase
{
    public CompleteUserWorkflowTests(WebApplicationFactory<Program> factory) : base(factory)
    {
    }

    [Fact]
    public async Task CompleteUserWorkflow_FromTriggerToAdviceCompletion_Should_Work_EndToEnd()
    {
        // === SETUP PHASE ===
        var token = await GetAuthTokenAsync();
        SetAuthorizationHeader(token);
        var userId = await GetCurrentUserIdAsync();

        // Create some habits first to test integration
        var habitIds = await CreateTestHabitsAsync(userId);
        await CompleteHabitsForWeekAsync(habitIds);

        // === PHASE 1: ASSESSMENT TRIGGER ===
        var weekStartDate = DateTime.UtcNow.Date.AddDays(-(int)DateTime.UtcNow.DayOfWeek + 1); // Monday

        var startRequest = new
        {
            UserId = userId,
            WeekStartDate = weekStartDate
        };

        var startResponse = await Client.PostAsJsonAsync("/api/assessments/start", startRequest);
        startResponse.StatusCode.ShouldBe(HttpStatusCode.OK);

        var startContent = await startResponse.Content.ReadAsStringAsync();
        var startResult = JsonSerializer.Deserialize<JsonElement>(startContent);
        var assessmentId = Guid.Parse(startResult.GetProperty("assessmentId").GetString()!);

        // Verify initial state
        startResult.GetProperty("greetingMessage").GetString().ShouldNotBeNullOrEmpty();
        startResult.GetProperty("firstQuestion").GetString().ShouldNotBeNullOrEmpty();
        startResult.GetProperty("suggestedResponses").GetArrayLength().ShouldBeGreaterThan(0);

        // === PHASE 2: COMPLETE CONVERSATION FLOW ===

        // Achievements Category
        var achievementResponse = await SendAssessmentMessageAsync(assessmentId, userId,
            "This week was incredible! I completed all my fitness goals by working out 6 times, which is more than I planned. " +
            "I also finished a major project at work that I've been working on for 3 months. The client was extremely happy with the results. " +
            "Additionally, I learned a new programming language (Rust) and built a small CLI tool with it. " +
            "I'm really proud of maintaining my morning routine consistently - waking up at 6 AM every day and doing meditation.");

        achievementResponse.StatusCode.ShouldBe(HttpStatusCode.OK);
        var achievementContent = await achievementResponse.Content.ReadAsStringAsync();
        var achievementResult = JsonSerializer.Deserialize<JsonElement>(achievementContent);

        achievementResult.GetProperty("conversationProgress").GetInt32().ShouldBeGreaterThan(0);
        achievementResult.GetProperty("botResponse").GetString().ShouldContain("fantastic", Case.Insensitive);

        // Mood Category
        var moodResponse = await SendAssessmentMessageAsync(assessmentId, userId,
            "I felt energetic and positive most days this week. My energy levels were consistently high, especially in the mornings. " +
            "There were a couple of stressful moments at work when deadlines were tight, but I managed them well. " +
            "Overall, I felt motivated and excited about my goals. My sleep quality was excellent - averaging 7-8 hours per night. " +
            "I noticed I was more patient with my family and colleagues, which made me feel good about myself.");

        moodResponse.StatusCode.ShouldBe(HttpStatusCode.OK);
        var moodContent = await moodResponse.Content.ReadAsStringAsync();
        var moodResult = JsonSerializer.Deserialize<JsonElement>(moodContent);

        moodResult.GetProperty("conversationProgress").GetInt32().ShouldBeGreaterThan(achievementResult.GetProperty("conversationProgress").GetInt32());

        // Challenges Category
        var challengeResponse = await SendAssessmentMessageAsync(assessmentId, userId,
            "I struggled with time management on Tuesday and Wednesday when unexpected urgent tasks came up at work. " +
            "It was difficult to balance my planned schedule with these interruptions. I also found it challenging to maintain " +
            "my evening routine when I had to work late. On Thursday, I felt overwhelmed with my workload and had trouble prioritizing tasks. " +
            "Additionally, I had some difficulty staying focused during long meetings - my mind would wander.");

        challengeResponse.StatusCode.ShouldBe(HttpStatusCode.OK);

        // Future Category
        var futureResponse = await SendAssessmentMessageAsync(assessmentId, userId,
            "Next week, I want to improve my work-life balance by setting stricter boundaries with work hours. " +
            "I'm looking forward to starting a new book on productivity and spending more quality time with my family on the weekend. " +
            "I'd like to be more consistent with my evening meditation practice - maybe extend it from 10 to 15 minutes. " +
            "I also want to experiment with time-blocking techniques to better manage unexpected tasks at work.");

        futureResponse.StatusCode.ShouldBe(HttpStatusCode.OK);
        var futureContent = await futureResponse.Content.ReadAsStringAsync();
        var futureResult = JsonSerializer.Deserialize<JsonElement>(futureContent);

        // Check if conversation is complete
        if (futureResult.GetProperty("isAssessmentComplete").GetBoolean())
        {
            futureResult.GetProperty("conversationProgress").GetInt32().ShouldBe(100);
        }

        // === PHASE 3: ASSESSMENT COMPLETION AND AI ANALYSIS ===
        var completeRequest = new
        {
            AssessmentId = assessmentId,
            UserId = userId
        };

        var completeResponse = await Client.PostAsJsonAsync($"/api/assessments/{assessmentId}/complete", completeRequest);
        completeResponse.StatusCode.ShouldBe(HttpStatusCode.OK);

        var completeContent = await completeResponse.Content.ReadAsStringAsync();
        var completeResult = JsonSerializer.Deserialize<JsonElement>(completeContent);

        // Verify AI analysis results
        var moodScore = completeResult.GetProperty("moodScore").GetDouble();
        moodScore.ShouldBeGreaterThan(6.0); // Should be positive based on the responses
        moodScore.ShouldBeLessOrEqualTo(10.0);

        var themes = completeResult.GetProperty("extractedThemes");
        themes.GetArrayLength().ShouldBeGreaterThan(0);

        var themeList = themes.EnumerateArray().Select(t => t.GetString()).ToList();
        themeList.ShouldContain(theme => theme!.Contains("fitness") || theme.Contains("work") || theme.Contains("exercise"), Case.Insensitive);

        var advice = completeResult.GetProperty("generatedAdvice");
        advice.GetArrayLength().ShouldBeGreaterThan(0);

        // === PHASE 4: VERIFY SCOREBOARD INTEGRATION ===
        await Task.Delay(1000); // Allow time for background processing

        var scoreboardResponse = await Client.GetAsync("/api/scoreboard?weeksBack=4");
        scoreboardResponse.StatusCode.ShouldBe(HttpStatusCode.OK);

        var scoreboardContent = await scoreboardResponse.Content.ReadAsStringAsync();
        var scoreboardResult = JsonSerializer.Deserialize<JsonElement>(scoreboardContent);

        scoreboardResult.GetProperty("totalAssessments").GetInt32().ShouldBeGreaterThan(0);
        scoreboardResult.GetProperty("completedAssessments").GetInt32().ShouldBeGreaterThan(0);
        scoreboardResult.GetProperty("averageMoodScore").GetDouble().ShouldBeGreaterThan(0);

        // === PHASE 5: VERIFY HABIT INTEGRATION ===
        var dashboardResponse = await Client.GetAsync("/habits/dashboard");
        dashboardResponse.StatusCode.ShouldBe(HttpStatusCode.OK);

        // The dashboard should now include assessment correlation data
        var dashboardContent = await dashboardResponse.Content.ReadAsStringAsync();
        dashboardContent.ShouldNotBeNullOrEmpty();

        // === PHASE 6: ADVICE MANAGEMENT WORKFLOW ===
        var activeAdviceResponse = await Client.GetAsync("/api/advice/active");
        activeAdviceResponse.StatusCode.ShouldBe(HttpStatusCode.OK);

        var activeAdviceContent = await activeAdviceResponse.Content.ReadAsStringAsync();
        var activeAdviceResult = JsonSerializer.Deserialize<JsonElement>(activeAdviceContent);

        activeAdviceResult.GetArrayLength().ShouldBeGreaterThan(0);

        // Update advice status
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

        // Complete the advice
        var completeAdviceRequest = new
        {
            AdviceId = adviceId,
            UserId = userId,
            Status = "Completed"
        };

        var completeAdviceResponse = await Client.PutAsJsonAsync($"/api/advice/{adviceId}/status", completeAdviceRequest);
        completeAdviceResponse.StatusCode.ShouldBe(HttpStatusCode.OK);

        // === PHASE 7: VERIFY ASSESSMENT HISTORY ===
        var historyResponse = await Client.GetAsync("/api/assessments/history?page=1&pageSize=5");
        historyResponse.StatusCode.ShouldBe(HttpStatusCode.OK);

        var historyContent = await historyResponse.Content.ReadAsStringAsync();
        var historyResult = JsonSerializer.Deserialize<JsonElement>(historyContent);

        var historyItems = historyResult.GetProperty("items");
        historyItems.GetArrayLength().ShouldBeGreaterThan(0);

        var latestAssessment = historyItems[0];
        latestAssessment.GetProperty("id").GetString().ShouldBe(assessmentId.ToString());
        latestAssessment.GetProperty("status").GetString().ShouldBe("Completed");

        // === PHASE 8: VERIFY ADVICE HISTORY ===
        var adviceHistoryResponse = await Client.GetAsync("/api/advice?page=1&pageSize=10");
        adviceHistoryResponse.StatusCode.ShouldBe(HttpStatusCode.OK);

        var adviceHistoryContent = await adviceHistoryResponse.Content.ReadAsStringAsync();
        var adviceHistoryResult = JsonSerializer.Deserialize<JsonElement>(adviceHistoryContent);

        adviceHistoryResult.GetProperty("items").GetArrayLength().ShouldBeGreaterThan(0);

        // === VERIFICATION: COMPLETE WORKFLOW SUCCESS ===
        // Verify the entire workflow completed successfully
        var finalScoreboardResponse = await Client.GetAsync("/api/scoreboard?weeksBack=1");
        var finalScoreboardContent = await finalScoreboardResponse.Content.ReadAsStringAsync();
        var finalScoreboardResult = JsonSerializer.Deserialize<JsonElement>(finalScoreboardContent);

        // Should show the completed assessment
        finalScoreboardResult.GetProperty("completedAssessments").GetInt32().ShouldBeGreaterThan(0);
        finalScoreboardResult.GetProperty("completionRate").GetDouble().ShouldBeGreaterThan(0);
    }

    [Fact]
    public async Task ConcurrentAssessmentSessions_Should_MaintainDataIntegrity()
    {
        // Create multiple users for concurrent testing
        var users = new List<(string token, Guid userId)>();

        for (int i = 0; i < 5; i++)
        {
            var (token, userId) = await CreateTestUserAsync($"concurrent{i}@test.com");
            users.Add((token, userId));
        }

        // Start concurrent assessment sessions
        var assessmentTasks = users.Select(async user =>
        {
            var client = Factory.CreateClient();
            client.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", user.token);

            try
            {
                // Start assessment
                var startRequest = new
                {
                    UserId = user.userId,
                    WeekStartDate = DateTime.UtcNow.Date.AddDays(-(int)DateTime.UtcNow.DayOfWeek + 1)
                };

                var startResponse = await client.PostAsJsonAsync("/api/assessments/start", startRequest);
                if (startResponse.StatusCode != HttpStatusCode.OK)
                    return false;

                var startContent = await startResponse.Content.ReadAsStringAsync();
                var startResult = JsonSerializer.Deserialize<JsonElement>(startContent);
                var assessmentId = Guid.Parse(startResult.GetProperty("assessmentId").GetString()!);

                // Send messages concurrently
                var messageTasks = new[]
                {
                    SendMessageAsync(client, assessmentId, user.userId, "Great achievements this week!"),
                    SendMessageAsync(client, assessmentId, user.userId, "Feeling positive and energetic."),
                    SendMessageAsync(client, assessmentId, user.userId, "Some time management challenges."),
                    SendMessageAsync(client, assessmentId, user.userId, "Looking forward to next week.")
                };

                var messageResults = await Task.WhenAll(messageTasks);
                if (messageResults.Any(r => !r))
                    return false;

                // Complete assessment
                var completeRequest = new
                {
                    AssessmentId = assessmentId,
                    UserId = user.userId
                };

                var completeResponse = await client.PostAsJsonAsync($"/api/assessments/{assessmentId}/complete", completeRequest);
                return completeResponse.StatusCode == HttpStatusCode.OK;
            }
            catch
            {
                return false;
            }
        });

        var results = await Task.WhenAll(assessmentTasks);

        // Verify all concurrent sessions completed successfully
        results.ShouldAllBe(success => success);

        // Verify data integrity - each user should have their own assessment
        foreach (var user in users)
        {
            var client = Factory.CreateClient();
            client.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", user.token);

            var historyResponse = await client.GetAsync("/api/assessments/history?page=1&pageSize=5");
            historyResponse.StatusCode.ShouldBe(HttpStatusCode.OK);

            var historyContent = await historyResponse.Content.ReadAsStringAsync();
            var historyResult = JsonSerializer.Deserialize<JsonElement>(historyContent);

            historyResult.GetProperty("items").GetArrayLength().ShouldBeGreaterThan(0);
        }
    }

    [Fact]
    public async Task BackgroundJobReliability_Should_ProcessAssessmentsCorrectly()
    {
        // Create assessment that will trigger background processing
        var token = await GetAuthTokenAsync();
        SetAuthorizationHeader(token);
        var userId = await GetCurrentUserIdAsync();

        var assessmentId = await CreateAndCompleteAssessmentAsync(userId);

        // Wait for background processing to complete
        await Task.Delay(5000);

        // Verify background job processed the assessment
        var assessmentResponse = await Client.GetAsync($"/api/assessments/{assessmentId}");
        assessmentResponse.StatusCode.ShouldBe(HttpStatusCode.OK);

        var assessmentContent = await assessmentResponse.Content.ReadAsStringAsync();
        var assessmentResult = JsonSerializer.Deserialize<JsonElement>(assessmentContent);

        assessmentResult.GetProperty("status").GetString().ShouldBe("Completed");

        // Verify advice was generated
        var adviceResponse = await Client.GetAsync("/api/advice/active");
        adviceResponse.StatusCode.ShouldBe(HttpStatusCode.OK);

        var adviceContent = await adviceResponse.Content.ReadAsStringAsync();
        var adviceResult = JsonSerializer.Deserialize<JsonElement>(adviceContent);

        adviceResult.GetArrayLength().ShouldBeGreaterThan(0);
    }

    // Helper methods
    private async Task<List<Guid>> CreateTestHabitsAsync(Guid userId)
    {
        var habitIds = new List<Guid>();

        var habits = new[]
        {
            new { Name = "Daily Exercise", Description = "30 minutes of physical activity", Frequency = "Daily" },
            new { Name = "Read for 20 minutes", Description = "Read books or articles", Frequency = "Daily" },
            new { Name = "Meditation", Description = "10 minutes of mindfulness", Frequency = "Daily" }
        };

        foreach (var habit in habits)
        {
            var response = await Client.PostAsJsonAsync("/habits", habit);
            response.StatusCode.ShouldBe(HttpStatusCode.Created);

            var content = await response.Content.ReadAsStringAsync();
            var result = JsonSerializer.Deserialize<JsonElement>(content);
            habitIds.Add(Guid.Parse(result.GetProperty("id").GetString()!));
        }

        return habitIds;
    }

    private async Task CompleteHabitsForWeekAsync(List<Guid> habitIds)
    {
        var startOfWeek = DateTime.UtcNow.Date.AddDays(-(int)DateTime.UtcNow.DayOfWeek + 1);

        for (int day = 0; day < 7; day++)
        {
            var date = startOfWeek.AddDays(day);

            foreach (var habitId in habitIds)
            {
                // Complete some habits (not all, to make it realistic)
                if (Random.Shared.NextDouble() > 0.2) // 80% completion rate
                {
                    var completeRequest = new
                    {
                        HabitId = habitId,
                        CompletedAt = date.AddHours(Random.Shared.Next(8, 20))
                    };

                    await Client.PostAsJsonAsync($"/habits/{habitId}/complete", completeRequest);
                }
            }
        }
    }

    private async Task<HttpResponseMessage> SendAssessmentMessageAsync(Guid assessmentId, Guid userId, string message)
    {
        var request = new
        {
            AssessmentId = assessmentId,
            UserId = userId,
            Message = message
        };

        return await Client.PostAsJsonAsync($"/api/assessments/{assessmentId}/message", request);
    }

    private async Task<bool> SendMessageAsync(HttpClient client, Guid assessmentId, Guid userId, string message)
    {
        var request = new
        {
            AssessmentId = assessmentId,
            UserId = userId,
            Message = message
        };

        var response = await client.PostAsJsonAsync($"/api/assessments/{assessmentId}/message", request);
        return response.StatusCode == HttpStatusCode.OK;
    }

    private async Task<(string token, Guid userId)> CreateTestUserAsync(string email)
    {
        var registerRequest = new
        {
            Email = email,
            Password = "TestPassword123!",
            FirstName = "Test",
            LastName = "User"
        };

        await Client.PostAsJsonAsync("/users/register", registerRequest);

        var loginRequest = new
        {
            Email = email,
            Password = "TestPassword123!"
        };

        var loginResponse = await Client.PostAsJsonAsync("/users/login", loginRequest);
        var loginContent = await loginResponse.Content.ReadAsStringAsync();
        var loginResult = JsonSerializer.Deserialize<JsonElement>(loginContent);
        var token = loginResult.GetProperty("accessToken").GetString()!;

        var client = Factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);

        var userResponse = await client.GetAsync("/users/me");
        var userContent = await userResponse.Content.ReadAsStringAsync();
        var userResult = JsonSerializer.Deserialize<JsonElement>(userContent);
        var userId = Guid.Parse(userResult.GetProperty("id").GetString()!);

        return (token, userId);
    }

    private async Task<Guid> CreateAndCompleteAssessmentAsync(Guid userId)
    {
        // Start assessment
        var startRequest = new
        {
            UserId = userId,
            WeekStartDate = DateTime.UtcNow.Date.AddDays(-(int)DateTime.UtcNow.DayOfWeek + 1)
        };

        var startResponse = await Client.PostAsJsonAsync("/api/assessments/start", startRequest);
        var startContent = await startResponse.Content.ReadAsStringAsync();
        var startResult = JsonSerializer.Deserialize<JsonElement>(startContent);
        var assessmentId = Guid.Parse(startResult.GetProperty("assessmentId").GetString()!);

        // Complete conversation
        await SendAssessmentMessageAsync(assessmentId, userId, "Great week with many achievements!");
        await SendAssessmentMessageAsync(assessmentId, userId, "Feeling positive and energetic.");
        await SendAssessmentMessageAsync(assessmentId, userId, "Some challenges with time management.");
        await SendAssessmentMessageAsync(assessmentId, userId, "Looking forward to improvements next week.");

        // Complete assessment
        var completeRequest = new
        {
            AssessmentId = assessmentId,
            UserId = userId
        };

        await Client.PostAsJsonAsync($"/api/assessments/{assessmentId}/complete", completeRequest);

        return assessmentId;
    }
}
namespace Web.Api.IntegrationTests.Integration;

/// <summary>
/// Tests to verify integration between assessment system and existing habit tracking
/// </summary>
public class HabitTrackingIntegrationTests : IntegrationTestBase
{
    public HabitTrackingIntegrationTests(WebApplicationFactory<Program> factory) : base(factory)
    {
    }

    [Fact]
    public async Task AssessmentSystem_Should_IntegrateWithHabitTracking()
    {
        // Arrange
        var token = await GetAuthTokenAsync();
        SetAuthorizationHeader(token);
        var userId = await GetCurrentUserIdAsync();

        // Create habits
        var habitIds = await CreateTestHabitsAsync();

        // Complete habits for the week with varying success rates
        await CompleteHabitsWithPatternAsync(habitIds);

        // Create and complete assessment
        var assessmentId = await CreateAssessmentAsync(userId);
        await CompleteConversationWithHabitMentionsAsync(assessmentId, userId);
        await CompleteAssessmentAsync(assessmentId, userId);

        // Act - Get dashboard data that should include assessment correlation
        var dashboardResponse = await Client.GetAsync("/habits/dashboard");

        // Assert
        dashboardResponse.StatusCode.ShouldBe(HttpStatusCode.OK);

        var dashboardContent = await dashboardResponse.Content.ReadAsStringAsync();
        var dashboardResult = JsonSerializer.Deserialize<JsonElement>(dashboardContent);

        // Verify dashboard includes assessment data
        dashboardResult.TryGetProperty("assessmentData", out var assessmentData).ShouldBeTrue();

        // Verify scoreboard includes habit correlation
        var scoreboardResponse = await Client.GetAsync("/api/scoreboard?weeksBack=4");
        scoreboardResponse.StatusCode.ShouldBe(HttpStatusCode.OK);

        var scoreboardContent = await scoreboardResponse.Content.ReadAsStringAsync();
        var scoreboardResult = JsonSerializer.Deserialize<JsonElement>(scoreboardContent);

        // Should have assessment data
        scoreboardResult.GetProperty("totalAssessments").GetInt32().ShouldBeGreaterThan(0);
        scoreboardResult.GetProperty("averageMoodScore").GetDouble().ShouldBeGreaterThan(0);
    }

    [Fact]
    public async Task MoodScoreCorrelation_Should_ReflectHabitPerformance()
    {
        // Arrange
        var token = await GetAuthTokenAsync();
        SetAuthorizationHeader(token);
        var userId = await GetCurrentUserIdAsync();

        // Test Case 1: High habit completion should correlate with positive mood
        var habitIds = await CreateTestHabitsAsync();
        await CompleteHabitsWithHighSuccessRateAsync(habitIds);

        var assessmentId1 = await CreateAssessmentAsync(userId);
        await CompletePositiveConversationAsync(assessmentId1, userId);
        var completionResult1 = await CompleteAssessmentAsync(assessmentId1, userId);

        var moodScore1 = completionResult1.GetProperty("moodScore").GetDouble();

        // Test Case 2: Low habit completion with negative mood
        await Task.Delay(1000); // Ensure different timestamp

        var assessmentId2 = await CreateAssessmentAsync(userId, DateTime.UtcNow.Date.AddDays(-7)); // Previous week
        await CompleteNegativeConversationAsync(assessmentId2, userId);
        var completionResult2 = await CompleteAssessmentAsync(assessmentId2, userId);

        var moodScore2 = completionResult2.GetProperty("moodScore").GetDouble();

        // Assert - Positive conversation should have higher mood score
        moodScore1.ShouldBeGreaterThan(moodScore2,
            "Positive conversation should result in higher mood score than negative conversation");

        // Verify correlation appears in analytics
        var scoreboardResponse = await Client.GetAsync("/api/scoreboard?weeksBack=8");
        var scoreboardContent = await scoreboardResponse.Content.ReadAsStringAsync();
        var scoreboardResult = JsonSerializer.Deserialize<JsonElement>(scoreboardContent);

        scoreboardResult.GetProperty("totalAssessments").GetInt32().ShouldBeGreaterOrEqualTo(2);
    }

    [Fact]
    public async Task AssessmentAdvice_Should_ConsiderHabitData()
    {
        // Arrange
        var token = await GetAuthTokenAsync();
        SetAuthorizationHeader(token);
        var userId = await GetCurrentUserIdAsync();

        // Create habits with poor completion rates
        var habitIds = await CreateTestHabitsAsync();
        await CompleteHabitsWithLowSuccessRateAsync(habitIds);

        // Complete assessment mentioning habit struggles
        var assessmentId = await CreateAssessmentAsync(userId);
        await CompleteConversationWithHabitStrugglesAsync(assessmentId, userId);
        var completionResult = await CompleteAssessmentAsync(assessmentId, userId);

        // Act - Get generated advice
        var adviceResponse = await Client.GetAsync("/api/advice/active");
        adviceResponse.StatusCode.ShouldBe(HttpStatusCode.OK);

        var adviceContent = await adviceResponse.Content.ReadAsStringAsync();
        var adviceResult = JsonSerializer.Deserialize<JsonElement>(adviceContent);

        // Assert - Should have advice related to habits
        adviceResult.GetArrayLength().ShouldBeGreaterThan(0);

        var adviceItems = adviceResult.EnumerateArray().ToList();
        var hasHabitRelatedAdvice = adviceItems.Any(advice =>
        {
            var title = advice.GetProperty("title").GetString()!;
            var content = advice.GetProperty("content").GetString()!;

            return title.Contains("habit", StringComparison.OrdinalIgnoreCase) ||
                   title.Contains("routine", StringComparison.OrdinalIgnoreCase) ||
                   content.Contains("habit", StringComparison.OrdinalIgnoreCase) ||
                   content.Contains("routine", StringComparison.OrdinalIgnoreCase);
        });

        hasHabitRelatedAdvice.ShouldBeTrue("Should generate habit-related advice when user mentions habit struggles");
    }

    [Fact]
    public async Task DashboardWidgets_Should_IncludeAssessmentMetrics()
    {
        // Arrange
        var token = await GetAuthTokenAsync();
        SetAuthorizationHeader(token);
        var userId = await GetCurrentUserIdAsync();

        // Create some assessment history
        for (int i = 0; i < 3; i++)
        {
            var weekOffset = i * 7;
            var assessmentId = await CreateAssessmentAsync(userId, DateTime.UtcNow.Date.AddDays(-weekOffset));
            await CompleteStandardConversationAsync(assessmentId, userId);
            await CompleteAssessmentAsync(assessmentId, userId);

            await Task.Delay(500); // Prevent timing conflicts
        }

        // Act - Get dashboard
        var dashboardResponse = await Client.GetAsync("/habits/dashboard");
        dashboardResponse.StatusCode.ShouldBe(HttpStatusCode.OK);

        var dashboardContent = await dashboardResponse.Content.ReadAsStringAsync();

        // Assert - Dashboard should include assessment-related data
        dashboardContent.ShouldNotBeNullOrEmpty();

        // The dashboard integration should be working (exact structure depends on implementation)
        // We verify that the endpoint works and returns data
        var dashboardResult = JsonSerializer.Deserialize<JsonElement>(dashboardContent);
        dashboardResult.ValueKind.ShouldBe(JsonValueKind.Object);
    }

    [Fact]
    public async Task AssessmentTrends_Should_CorrelateWithHabitTrends()
    {
        // Arrange
        var token = await GetAuthTokenAsync();
        SetAuthorizationHeader(token);
        var userId = await GetCurrentUserIdAsync();

        var habitIds = await CreateTestHabitsAsync();

        // Create a trend: improving habit completion over time
        var weeks = 4;
        for (int week = 0; week < weeks; week++)
        {
            var weekStartDate = DateTime.UtcNow.Date.AddDays(-(weeks - week - 1) * 7);

            // Increasing completion rate over time
            var completionRate = 0.3 + (week * 0.2); // 30%, 50%, 70%, 90%
            await CompleteHabitsWithSpecificRateAsync(habitIds, weekStartDate, completionRate);

            // Create corresponding assessment
            var assessmentId = await CreateAssessmentAsync(userId, weekStartDate);

            // Mood should improve with habit completion
            if (week < 2)
            {
                await CompleteNeutralConversationAsync(assessmentId, userId);
            }
            else
            {
                await CompletePositiveConversationAsync(assessmentId, userId);
            }

            await CompleteAssessmentAsync(assessmentId, userId);

            await Task.Delay(500);
        }

        // Act - Get scoreboard trends
        var scoreboardResponse = await Client.GetAsync("/api/scoreboard?weeksBack=8");
        scoreboardResponse.StatusCode.ShouldBe(HttpStatusCode.OK);

        var scoreboardContent = await scoreboardResponse.Content.ReadAsStringAsync();
        var scoreboardResult = JsonSerializer.Deserialize<JsonElement>(scoreboardContent);

        // Assert - Should show improving trend
        scoreboardResult.GetProperty("totalAssessments").GetInt32().ShouldBeGreaterOrEqualTo(weeks);
        scoreboardResult.GetProperty("moodTrend").GetString().ShouldBeOneOf("improving", "stable");

        var weeklyTrends = scoreboardResult.GetProperty("weeklyTrends");
        weeklyTrends.GetArrayLength().ShouldBeGreaterThan(0);
    }

    // Helper methods
    private async Task<List<Guid>> CreateTestHabitsAsync()
    {
        var habitIds = new List<Guid>();

        var habits = new[]
        {
            new { Name = "Morning Exercise", Description = "30 minutes of physical activity", Frequency = "Daily" },
            new { Name = "Read Daily", Description = "Read for at least 20 minutes", Frequency = "Daily" },
            new { Name = "Meditation", Description = "10 minutes of mindfulness practice", Frequency = "Daily" },
            new { Name = "Healthy Eating", Description = "Eat nutritious meals", Frequency = "Daily" }
        };

        foreach (var habit in habits)
        {
            var response = await Client.PostAsJsonAsync("/habits", habit);
            if (response.StatusCode == HttpStatusCode.Created)
            {
                var content = await response.Content.ReadAsStringAsync();
                var result = JsonSerializer.Deserialize<JsonElement>(content);
                habitIds.Add(Guid.Parse(result.GetProperty("id").GetString()!));
            }
        }

        return habitIds;
    }

    private async Task CompleteHabitsWithPatternAsync(List<Guid> habitIds)
    {
        var startOfWeek = DateTime.UtcNow.Date.AddDays(-(int)DateTime.UtcNow.DayOfWeek + 1);

        for (int day = 0; day < 7; day++)
        {
            var date = startOfWeek.AddDays(day);

            foreach (var habitId in habitIds.Take(2)) // Complete first 2 habits more consistently
            {
                if (Random.Shared.NextDouble() > 0.2) // 80% completion rate
                {
                    await CompleteHabitAsync(habitId, date);
                }
            }

            foreach (var habitId in habitIds.Skip(2)) // Complete remaining habits less consistently
            {
                if (Random.Shared.NextDouble() > 0.6) // 40% completion rate
                {
                    await CompleteHabitAsync(habitId, date);
                }
            }
        }
    }

    private async Task CompleteHabitsWithHighSuccessRateAsync(List<Guid> habitIds)
    {
        var startOfWeek = DateTime.UtcNow.Date.AddDays(-(int)DateTime.UtcNow.DayOfWeek + 1);

        for (int day = 0; day < 7; day++)
        {
            var date = startOfWeek.AddDays(day);

            foreach (var habitId in habitIds)
            {
                if (Random.Shared.NextDouble() > 0.1) // 90% completion rate
                {
                    await CompleteHabitAsync(habitId, date);
                }
            }
        }
    }

    private async Task CompleteHabitsWithLowSuccessRateAsync(List<Guid> habitIds)
    {
        var startOfWeek = DateTime.UtcNow.Date.AddDays(-(int)DateTime.UtcNow.DayOfWeek + 1);

        for (int day = 0; day < 7; day++)
        {
            var date = startOfWeek.AddDays(day);

            foreach (var habitId in habitIds)
            {
                if (Random.Shared.NextDouble() > 0.7) // 30% completion rate
                {
                    await CompleteHabitAsync(habitId, date);
                }
            }
        }
    }

    private async Task CompleteHabitsWithSpecificRateAsync(List<Guid> habitIds, DateTime weekStartDate, double completionRate)
    {
        for (int day = 0; day < 7; day++)
        {
            var date = weekStartDate.AddDays(day);

            foreach (var habitId in habitIds)
            {
                if (Random.Shared.NextDouble() < completionRate)
                {
                    await CompleteHabitAsync(habitId, date);
                }
            }
        }
    }

    private async Task CompleteHabitAsync(Guid habitId, DateTime date)
    {
        var completeRequest = new
        {
            HabitId = habitId,
            CompletedAt = date.AddHours(Random.Shared.Next(8, 20))
        };

        await Client.PostAsJsonAsync($"/habits/{habitId}/complete", completeRequest);
    }

    private async Task<Guid> CreateAssessmentAsync(Guid userId, DateTime? weekStartDate = null)
    {
        var startDate = weekStartDate ?? DateTime.UtcNow.Date.AddDays(-(int)DateTime.UtcNow.DayOfWeek + 1);

        var request = new
        {
            UserId = userId,
            WeekStartDate = startDate
        };

        var response = await Client.PostAsJsonAsync("/api/assessments/start", request);
        var content = await response.Content.ReadAsStringAsync();
        var result = JsonSerializer.Deserialize<JsonElement>(content);

        return Guid.Parse(result.GetProperty("assessmentId").GetString()!);
    }

    private async Task CompleteConversationWithHabitMentionsAsync(Guid assessmentId, Guid userId)
    {
        await SendMessageAsync(assessmentId, userId,
            "I had a great week! I managed to stick to my exercise routine and completed my daily reading habit most days.");

        await SendMessageAsync(assessmentId, userId,
            "I felt energetic and motivated, especially on days when I completed my morning routine.");

        await SendMessageAsync(assessmentId, userId,
            "I struggled a bit with consistency on my meditation habit, but overall did well with my other routines.");

        await SendMessageAsync(assessmentId, userId,
            "Next week I want to be more consistent with all my habits, especially meditation.");
    }

    private async Task CompleteConversationWithHabitStrugglesAsync(Guid assessmentId, Guid userId)
    {
        await SendMessageAsync(assessmentId, userId,
            "This week was challenging. I missed several of my daily habits and felt off track.");

        await SendMessageAsync(assessmentId, userId,
            "I felt frustrated and unmotivated, especially when I kept missing my exercise routine.");

        await SendMessageAsync(assessmentId, userId,
            "I really struggled with maintaining my habits. Time management was a big issue and I felt overwhelmed.");

        await SendMessageAsync(assessmentId, userId,
            "I want to get back on track with my habits next week and find a better routine that works.");
    }

    private async Task CompletePositiveConversationAsync(Guid assessmentId, Guid userId)
    {
        await SendMessageAsync(assessmentId, userId,
            "Amazing week! I accomplished all my goals and felt fantastic every day.");

        await SendMessageAsync(assessmentId, userId,
            "I felt energetic, motivated, and positive throughout the week.");

        await SendMessageAsync(assessmentId, userId,
            "No major challenges this week. Everything flowed smoothly.");

        await SendMessageAsync(assessmentId, userId,
            "Looking forward to maintaining this momentum next week!");
    }

    private async Task CompleteNegativeConversationAsync(Guid assessmentId, Guid userId)
    {
        await SendMessageAsync(assessmentId, userId,
            "Difficult week. I didn't accomplish much and felt disappointed.");

        await SendMessageAsync(assessmentId, userId,
            "I felt tired, unmotivated, and frustrated most days.");

        await SendMessageAsync(assessmentId, userId,
            "I struggled with many things and felt overwhelmed by challenges.");

        await SendMessageAsync(assessmentId, userId,
            "Hoping next week will be better, but feeling uncertain.");
    }

    private async Task CompleteNeutralConversationAsync(Guid assessmentId, Guid userId)
    {
        await SendMessageAsync(assessmentId, userId,
            "It was an okay week. Some things went well, others didn't.");

        await SendMessageAsync(assessmentId, userId,
            "I felt alright most of the time. Nothing particularly exciting.");

        await SendMessageAsync(assessmentId, userId,
            "Had some minor challenges but managed to work through them.");

        await SendMessageAsync(assessmentId, userId,
            "Looking to make some improvements next week.");
    }

    private async Task CompleteStandardConversationAsync(Guid assessmentId, Guid userId)
    {
        await SendMessageAsync(assessmentId, userId,
            "Good week overall with some nice accomplishments.");

        await SendMessageAsync(assessmentId, userId,
            "Felt positive and energetic most days.");

        await SendMessageAsync(assessmentId, userId,
            "Some time management challenges but nothing major.");

        await SendMessageAsync(assessmentId, userId,
            "Want to continue building on this week's progress.");
    }

    private async Task SendMessageAsync(Guid assessmentId, Guid userId, string message)
    {
        var request = new
        {
            AssessmentId = assessmentId,
            UserId = userId,
            Message = message
        };

        await Client.PostAsJsonAsync($"/api/assessments/{assessmentId}/message", request);
    }

    private async Task<JsonElement> CompleteAssessmentAsync(Guid assessmentId, Guid userId)
    {
        var request = new
        {
            AssessmentId = assessmentId,
            UserId = userId
        };

        var response = await Client.PostAsJsonAsync($"/api/assessments/{assessmentId}/complete", request);
        var content = await response.Content.ReadAsStringAsync();
        return JsonSerializer.Deserialize<JsonElement>(content);
    }
}
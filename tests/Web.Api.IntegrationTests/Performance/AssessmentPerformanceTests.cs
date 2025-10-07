using System.Diagnostics;

namespace Web.Api.IntegrationTests.Performance;

public class AssessmentPerformanceTests : IntegrationTestBase
{
    public AssessmentPerformanceTests(WebApplicationFactory<Program> factory) : base(factory)
    {
    }

    [Fact]
    public async Task StartAssessment_Should_Complete_Within_Performance_Threshold()
    {
        // Arrange
        var token = await GetAuthTokenAsync();
        SetAuthorizationHeader(token);
        var userId = await GetCurrentUserIdAsync();

        var request = new
        {
            UserId = userId,
            WeekStartDate = DateTime.UtcNow.Date.AddDays(-(int)DateTime.UtcNow.DayOfWeek + 1)
        };

        var stopwatch = Stopwatch.StartNew();

        // Act
        var response = await Client.PostAsJsonAsync("/api/assessments/start", request);

        stopwatch.Stop();

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        stopwatch.ElapsedMilliseconds.ShouldBeLessThan(2000); // Should complete within 2 seconds
    }

    [Fact]
    public async Task SendMessage_Should_Complete_Within_Performance_Threshold()
    {
        // Arrange
        var token = await GetAuthTokenAsync();
        SetAuthorizationHeader(token);
        var userId = await GetCurrentUserIdAsync();

        var assessmentId = await StartAssessmentAsync(userId);

        var messageRequest = new
        {
            AssessmentId = assessmentId,
            UserId = userId,
            Message = "I had a great week with many accomplishments and positive experiences."
        };

        var stopwatch = Stopwatch.StartNew();

        // Act
        var response = await Client.PostAsJsonAsync($"/api/assessments/{assessmentId}/message", messageRequest);

        stopwatch.Stop();

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        stopwatch.ElapsedMilliseconds.ShouldBeLessThan(3000); // Should complete within 3 seconds (includes AI processing)
    }

    [Fact]
    public async Task CompleteAssessment_Should_Complete_Within_Performance_Threshold()
    {
        // Arrange
        var token = await GetAuthTokenAsync();
        SetAuthorizationHeader(token);
        var userId = await GetCurrentUserIdAsync();

        var assessmentId = await StartAssessmentAsync(userId);
        await CompleteFullConversationAsync(assessmentId, userId);

        var completeRequest = new
        {
            AssessmentId = assessmentId,
            UserId = userId
        };

        var stopwatch = Stopwatch.StartNew();

        // Act
        var response = await Client.PostAsJsonAsync($"/api/assessments/{assessmentId}/complete", completeRequest);

        stopwatch.Stop();

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        stopwatch.ElapsedMilliseconds.ShouldBeLessThan(5000); // Should complete within 5 seconds (includes full AI analysis)
    }

    [Fact]
    public async Task GetScoreboard_Should_Complete_Within_Performance_Threshold()
    {
        // Arrange
        var token = await GetAuthTokenAsync();
        SetAuthorizationHeader(token);

        // Create some test data
        var userId = await GetCurrentUserIdAsync();
        for (int i = 0; i < 3; i++)
        {
            var assessmentId = await StartAssessmentAsync(userId);
            await CompleteFullConversationAsync(assessmentId, userId);
            await CompleteAssessmentAsync(assessmentId, userId);
        }

        var stopwatch = Stopwatch.StartNew();

        // Act
        var response = await Client.GetAsync("/api/scoreboard");

        stopwatch.Stop();

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        stopwatch.ElapsedMilliseconds.ShouldBeLessThan(2000); // Should complete within 2 seconds
    }

    [Fact]
    public async Task GetAssessmentHistory_Should_Complete_Within_Performance_Threshold()
    {
        // Arrange
        var token = await GetAuthTokenAsync();
        SetAuthorizationHeader(token);

        var stopwatch = Stopwatch.StartNew();

        // Act
        var response = await Client.GetAsync("/api/assessments/history?page=1&pageSize=20");

        stopwatch.Stop();

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        stopwatch.ElapsedMilliseconds.ShouldBeLessThan(1500); // Should complete within 1.5 seconds
    }

    [Fact]
    public async Task ConcurrentAssessmentOperations_Should_Handle_Load()
    {
        // Arrange
        var token = await GetAuthTokenAsync();
        var userId = await GetCurrentUserIdAsync();

        var concurrentOperations = 10;
        var tasks = new List<Task<bool>>();

        // Act - Perform concurrent operations
        for (int i = 0; i < concurrentOperations; i++)
        {
            var taskIndex = i;
            tasks.Add(Task.Run(async () =>
            {
                try
                {
                    var client = Factory.CreateClient();
                    client.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);

                    var request = new
                    {
                        UserId = userId,
                        WeekStartDate = DateTime.UtcNow.Date.AddDays(-(int)DateTime.UtcNow.DayOfWeek + 1 - taskIndex) // Different weeks
                    };

                    var response = await client.PostAsJsonAsync("/api/assessments/start", request);
                    return response.StatusCode == HttpStatusCode.OK || response.StatusCode == HttpStatusCode.Conflict; // Conflict is acceptable for duplicate weeks
                }
                catch
                {
                    return false;
                }
            }));
        }

        var stopwatch = Stopwatch.StartNew();
        var results = await Task.WhenAll(tasks);
        stopwatch.Stop();

        // Assert
        results.Count(r => r).ShouldBeGreaterThan(concurrentOperations / 2); // At least half should succeed
        stopwatch.ElapsedMilliseconds.ShouldBeLessThan(10000); // Should complete within 10 seconds
    }

    [Fact]
    public async Task LargeConversationHistory_Should_Perform_Well()
    {
        // Arrange
        var token = await GetAuthTokenAsync();
        SetAuthorizationHeader(token);
        var userId = await GetCurrentUserIdAsync();

        var assessmentId = await StartAssessmentAsync(userId);

        // Send many messages to create a large conversation
        var messages = new[]
        {
            "I had an amazing week with lots of accomplishments.",
            "I completed my fitness goals and went to the gym 5 times.",
            "I finished reading a great book about personal development.",
            "I spent quality time with my family and friends.",
            "I learned new skills in my professional development.",
            "I maintained a positive attitude throughout the week.",
            "I faced some challenges but overcame them successfully.",
            "I practiced mindfulness and meditation daily.",
            "I ate healthy meals and stayed hydrated.",
            "I got good sleep and felt well-rested most days."
        };

        foreach (var message in messages)
        {
            var messageRequest = new
            {
                AssessmentId = assessmentId,
                UserId = userId,
                Message = message
            };

            await Client.PostAsJsonAsync($"/api/assessments/{assessmentId}/message", messageRequest);
        }

        var completeRequest = new
        {
            AssessmentId = assessmentId,
            UserId = userId
        };

        var stopwatch = Stopwatch.StartNew();

        // Act
        var response = await Client.PostAsJsonAsync($"/api/assessments/{assessmentId}/complete", completeRequest);

        stopwatch.Stop();

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        stopwatch.ElapsedMilliseconds.ShouldBeLessThan(8000); // Should complete within 8 seconds even with large conversation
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
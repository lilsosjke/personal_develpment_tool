namespace Web.Api.IntegrationTests.Endpoints;

public class AssessmentEndpointsTests : IntegrationTestBase
{
    public AssessmentEndpointsTests(WebApplicationFactory<Program> factory) : base(factory)
    {
    }

    [Fact]
    public async Task StartAssessment_WithValidRequest_Should_Return_Success()
    {
        // Arrange
        var token = await GetAuthTokenAsync();
        SetAuthorizationHeader(token);
        var userId = await GetCurrentUserIdAsync();

        var request = new
        {
            UserId = userId,
            WeekStartDate = DateTime.UtcNow.Date.AddDays(-(int)DateTime.UtcNow.DayOfWeek + 1) // Monday
        };

        // Act
        var response = await Client.PostAsJsonAsync("/api/assessments/start", request);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);

        var content = await response.Content.ReadAsStringAsync();
        var result = JsonSerializer.Deserialize<JsonElement>(content);

        result.GetProperty("assessmentId").GetString().ShouldNotBeNullOrEmpty();
        result.GetProperty("greetingMessage").GetString().ShouldNotBeNullOrEmpty();
        result.GetProperty("firstQuestion").GetString().ShouldNotBeNullOrEmpty();
        result.GetProperty("suggestedResponses").GetArrayLength().ShouldBeGreaterThan(0);
    }

    [Fact]
    public async Task StartAssessment_WithDuplicateWeek_Should_Return_Conflict()
    {
        // Arrange
        var token = await GetAuthTokenAsync();
        SetAuthorizationHeader(token);
        var userId = await GetCurrentUserIdAsync();
        var weekStartDate = DateTime.UtcNow.Date.AddDays(-(int)DateTime.UtcNow.DayOfWeek + 1);

        var request = new
        {
            UserId = userId,
            WeekStartDate = weekStartDate
        };

        // Create first assessment
        await Client.PostAsJsonAsync("/api/assessments/start", request);

        // Act - Try to create duplicate
        var response = await Client.PostAsJsonAsync("/api/assessments/start", request);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task SendMessage_WithValidMessage_Should_Return_BotResponse()
    {
        // Arrange
        var token = await GetAuthTokenAsync();
        SetAuthorizationHeader(token);
        var userId = await GetCurrentUserIdAsync();

        // Start assessment first
        var startRequest = new
        {
            UserId = userId,
            WeekStartDate = DateTime.UtcNow.Date.AddDays(-(int)DateTime.UtcNow.DayOfWeek + 1)
        };

        var startResponse = await Client.PostAsJsonAsync("/api/assessments/start", startRequest);
        var startContent = await startResponse.Content.ReadAsStringAsync();
        var startResult = JsonSerializer.Deserialize<JsonElement>(startContent);
        var assessmentId = Guid.Parse(startResult.GetProperty("assessmentId").GetString()!);

        var messageRequest = new
        {
            AssessmentId = assessmentId,
            UserId = userId,
            Message = "I had a great week! I accomplished my fitness goals and finished an important project."
        };

        // Act
        var response = await Client.PostAsJsonAsync($"/api/assessments/{assessmentId}/message", messageRequest);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);

        var content = await response.Content.ReadAsStringAsync();
        var result = JsonSerializer.Deserialize<JsonElement>(content);

        result.GetProperty("botResponse").GetString().ShouldNotBeNullOrEmpty();
        result.GetProperty("conversationProgress").GetInt32().ShouldBeGreaterThan(0);
        result.GetProperty("suggestedResponses").GetArrayLength().ShouldBeGreaterOrEqualTo(0);
    }

    [Fact]
    public async Task SendMessage_WithEmptyMessage_Should_Return_BadRequest()
    {
        // Arrange
        var token = await GetAuthTokenAsync();
        SetAuthorizationHeader(token);
        var userId = await GetCurrentUserIdAsync();

        // Start assessment first
        var startRequest = new
        {
            UserId = userId,
            WeekStartDate = DateTime.UtcNow.Date.AddDays(-(int)DateTime.UtcNow.DayOfWeek + 1)
        };

        var startResponse = await Client.PostAsJsonAsync("/api/assessments/start", startRequest);
        var startContent = await startResponse.Content.ReadAsStringAsync();
        var startResult = JsonSerializer.Deserialize<JsonElement>(startContent);
        var assessmentId = Guid.Parse(startResult.GetProperty("assessmentId").GetString()!);

        var messageRequest = new
        {
            AssessmentId = assessmentId,
            UserId = userId,
            Message = ""
        };

        // Act
        var response = await Client.PostAsJsonAsync($"/api/assessments/{assessmentId}/message", messageRequest);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task CompleteAssessment_WithFullConversation_Should_Return_Analysis()
    {
        // Arrange
        var token = await GetAuthTokenAsync();
        SetAuthorizationHeader(token);
        var userId = await GetCurrentUserIdAsync();

        // Start assessment
        var assessmentId = await StartAssessmentAsync(userId);

        // Complete full conversation
        await SendMessageAsync(assessmentId, userId, "I accomplished my fitness goals and finished a big project at work.");
        await SendMessageAsync(assessmentId, userId, "I felt energetic and positive most days this week.");
        await SendMessageAsync(assessmentId, userId, "I struggled a bit with time management but overall did well.");
        await SendMessageAsync(assessmentId, userId, "I want to improve my work-life balance next week.");

        var completeRequest = new
        {
            AssessmentId = assessmentId,
            UserId = userId
        };

        // Act
        var response = await Client.PostAsJsonAsync($"/api/assessments/{assessmentId}/complete", completeRequest);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);

        var content = await response.Content.ReadAsStringAsync();
        var result = JsonSerializer.Deserialize<JsonElement>(content);

        result.GetProperty("completionMessage").GetString().ShouldNotBeNullOrEmpty();
        result.GetProperty("moodScore").GetDouble().ShouldBeGreaterThan(0);
        result.GetProperty("extractedThemes").GetArrayLength().ShouldBeGreaterOrEqualTo(0);
        result.GetProperty("generatedAdvice").GetArrayLength().ShouldBeGreaterThan(0);
    }

    [Fact]
    public async Task CompleteAssessment_WithIncompleteConversation_Should_Return_BadRequest()
    {
        // Arrange
        var token = await GetAuthTokenAsync();
        SetAuthorizationHeader(token);
        var userId = await GetCurrentUserIdAsync();

        // Start assessment but don't complete conversation
        var assessmentId = await StartAssessmentAsync(userId);
        await SendMessageAsync(assessmentId, userId, "I had a good week.");

        var completeRequest = new
        {
            AssessmentId = assessmentId,
            UserId = userId
        };

        // Act
        var response = await Client.PostAsJsonAsync($"/api/assessments/{assessmentId}/complete", completeRequest);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task GetScoreboard_Should_Return_UserMetrics()
    {
        // Arrange
        var token = await GetAuthTokenAsync();
        SetAuthorizationHeader(token);

        // Act
        var response = await Client.GetAsync("/api/scoreboard");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);

        var content = await response.Content.ReadAsStringAsync();
        var result = JsonSerializer.Deserialize<JsonElement>(content);

        result.GetProperty("totalAssessments").GetInt32().ShouldBeGreaterOrEqualTo(0);
        result.GetProperty("averageMoodScore").GetDouble().ShouldBeGreaterOrEqualTo(0);
        result.GetProperty("completionRate").GetDouble().ShouldBeGreaterOrEqualTo(0);
    }

    [Fact]
    public async Task GetAssessmentHistory_Should_Return_PaginatedResults()
    {
        // Arrange
        var token = await GetAuthTokenAsync();
        SetAuthorizationHeader(token);

        // Act
        var response = await Client.GetAsync("/api/assessments/history?page=1&pageSize=10");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);

        var content = await response.Content.ReadAsStringAsync();
        var result = JsonSerializer.Deserialize<JsonElement>(content);

        result.GetProperty("items").GetArrayLength().ShouldBeGreaterOrEqualTo(0);
        result.GetProperty("totalCount").GetInt32().ShouldBeGreaterOrEqualTo(0);
        result.GetProperty("page").GetInt32().ShouldBe(1);
        result.GetProperty("pageSize").GetInt32().ShouldBe(10);
    }

    [Fact]
    public async Task GetActiveAdvice_Should_Return_CurrentTasks()
    {
        // Arrange
        var token = await GetAuthTokenAsync();
        SetAuthorizationHeader(token);

        // Act
        var response = await Client.GetAsync("/api/advice/active");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);

        var content = await response.Content.ReadAsStringAsync();
        var result = JsonSerializer.Deserialize<JsonElement>(content);

        result.GetArrayLength().ShouldBeGreaterOrEqualTo(0);
    }

    [Fact]
    public async Task UpdateAdviceStatus_WithValidRequest_Should_Return_Success()
    {
        // Arrange
        var token = await GetAuthTokenAsync();
        SetAuthorizationHeader(token);
        var userId = await GetCurrentUserIdAsync();

        // Complete an assessment to generate advice
        var assessmentId = await StartAssessmentAsync(userId);
        await CompleteFullConversationAsync(assessmentId, userId);
        await CompleteAssessmentAsync(assessmentId, userId);

        // Get active advice
        var adviceResponse = await Client.GetAsync("/api/advice/active");
        var adviceContent = await adviceResponse.Content.ReadAsStringAsync();
        var adviceResult = JsonSerializer.Deserialize<JsonElement>(adviceContent);

        if (adviceResult.GetArrayLength() > 0)
        {
            var firstAdvice = adviceResult[0];
            var adviceId = Guid.Parse(firstAdvice.GetProperty("id").GetString()!);

            var updateRequest = new
            {
                AdviceId = adviceId,
                UserId = userId,
                Status = "Completed"
            };

            // Act
            var response = await Client.PutAsJsonAsync($"/api/advice/{adviceId}/status", updateRequest);

            // Assert
            response.StatusCode.ShouldBe(HttpStatusCode.OK);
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

    private async Task CompleteFullConversationAsync(Guid assessmentId, Guid userId)
    {
        await SendMessageAsync(assessmentId, userId, "I accomplished my fitness goals and finished a big project at work.");
        await SendMessageAsync(assessmentId, userId, "I felt energetic and positive most days this week.");
        await SendMessageAsync(assessmentId, userId, "I struggled a bit with time management but overall did well.");
        await SendMessageAsync(assessmentId, userId, "I want to improve my work-life balance next week.");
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
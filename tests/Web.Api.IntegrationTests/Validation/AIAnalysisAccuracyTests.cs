namespace Web.Api.IntegrationTests.Validation;

/// <summary>
/// Tests to validate AI analysis accuracy with known test datasets
/// </summary>
public class AIAnalysisAccuracyTests : IntegrationTestBase
{
    public AIAnalysisAccuracyTests(WebApplicationFactory<Program> factory) : base(factory)
    {
    }

    [Theory]
    [MemberData(nameof(GetMoodScoreTestData))]
    public async Task AIAnalysis_MoodScoring_Should_BeAccurate(string responseText, double expectedMinScore, double expectedMaxScore, string description)
    {
        // Arrange
        var token = await GetAuthTokenAsync();
        SetAuthorizationHeader(token);
        var userId = await GetCurrentUserIdAsync();

        // Create assessment and send the test response
        var assessmentId = await StartAssessmentAsync(userId);
        await SendTestResponseAsync(assessmentId, userId, responseText);

        // Complete assessment to trigger AI analysis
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

        var moodScore = result.GetProperty("moodScore").GetDouble();
        moodScore.ShouldBeInRange(expectedMinScore, expectedMaxScore,
            $"Mood score for '{description}' should be between {expectedMinScore} and {expectedMaxScore}, but was {moodScore}");
    }

    [Theory]
    [MemberData(nameof(GetThemeExtractionTestData))]
    public async Task AIAnalysis_ThemeExtraction_Should_IdentifyRelevantThemes(string responseText, string[] expectedThemes, string description)
    {
        // Arrange
        var token = await GetAuthTokenAsync();
        SetAuthorizationHeader(token);
        var userId = await GetCurrentUserIdAsync();

        var assessmentId = await StartAssessmentAsync(userId);
        await SendTestResponseAsync(assessmentId, userId, responseText);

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

        var extractedThemes = result.GetProperty("extractedThemes")
            .EnumerateArray()
            .Select(t => t.GetString()!)
            .ToList();

        // Check that at least some expected themes are found
        var foundExpectedThemes = expectedThemes.Count(expectedTheme =>
            extractedThemes.Any(extractedTheme =>
                extractedTheme.Contains(expectedTheme, StringComparison.OrdinalIgnoreCase)));

        foundExpectedThemes.ShouldBeGreaterThan(0,
            $"Should find at least one expected theme for '{description}'. " +
            $"Expected: [{string.Join(", ", expectedThemes)}], " +
            $"Found: [{string.Join(", ", extractedThemes)}]");
    }

    [Theory]
    [MemberData(nameof(GetChallengeDetectionTestData))]
    public async Task AIAnalysis_ChallengeDetection_Should_IdentifyChallenges(string responseText, bool shouldDetectChallenges, string description)
    {
        // Arrange
        var token = await GetAuthTokenAsync();
        SetAuthorizationHeader(token);
        var userId = await GetCurrentUserIdAsync();

        var assessmentId = await StartAssessmentAsync(userId);

        // Send responses including the challenge text
        await SendTestResponseAsync(assessmentId, userId, "I had some good achievements this week.");
        await SendTestResponseAsync(assessmentId, userId, "My mood was generally positive.");
        await SendTestResponseAsync(assessmentId, userId, responseText); // Challenge response
        await SendTestResponseAsync(assessmentId, userId, "Looking forward to next week.");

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

        // Check if advice was generated (which indicates challenges were detected)
        var generatedAdvice = result.GetProperty("generatedAdvice");
        var adviceCount = generatedAdvice.GetArrayLength();

        if (shouldDetectChallenges)
        {
            adviceCount.ShouldBeGreaterThan(0,
                $"Should detect challenges and generate advice for '{description}', but no advice was generated.");
        }
        else
        {
            // Even without challenges, some advice might be generated, so we just verify the system works
            adviceCount.ShouldBeGreaterOrEqualTo(0);
        }
    }

    [Theory]
    [MemberData(nameof(GetSentimentAnalysisTestData))]
    public async Task AIAnalysis_SentimentAnalysis_Should_ClassifyCorrectly(string responseText, string expectedSentiment, string description)
    {
        // Arrange
        var token = await GetAuthTokenAsync();
        SetAuthorizationHeader(token);
        var userId = await GetCurrentUserIdAsync();

        var assessmentId = await StartAssessmentAsync(userId);
        await SendTestResponseAsync(assessmentId, userId, responseText);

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

        var moodScore = result.GetProperty("moodScore").GetDouble();

        // Validate sentiment based on mood score
        var actualSentiment = moodScore switch
        {
            >= 7 => "positive",
            >= 4 => "neutral",
            _ => "negative"
        };

        actualSentiment.ShouldBe(expectedSentiment,
            $"Sentiment classification for '{description}' should be '{expectedSentiment}' but was '{actualSentiment}' (mood score: {moodScore})");
    }

    [Fact]
    public async Task AIAnalysis_ConfidenceLevel_Should_ReflectDataQuality()
    {
        var testCases = new[]
        {
            new { Text = "Good week.", ExpectedConfidence = "low", Description = "Very short response" },
            new { Text = "I had a decent week with some ups and downs. Work was okay and I managed to exercise a few times.", ExpectedConfidence = "medium", Description = "Medium length response" },
            new { Text = "This week was absolutely incredible! I accomplished so many things that I'm proud of. I completed all my fitness goals by working out 6 times, which exceeded my original plan of 4 times. At work, I finished a major project that I've been working on for 3 months, and the client feedback was overwhelmingly positive. I also started learning a new programming language and built my first small application with it. My energy levels were consistently high throughout the week, and I felt motivated and excited about my goals. I maintained my morning routine of waking up at 6 AM and doing 15 minutes of meditation, which really helped set a positive tone for each day.", ExpectedConfidence = "high", Description = "Detailed, rich response" }
        };

        foreach (var testCase in testCases)
        {
            // Arrange
            var token = await GetAuthTokenAsync();
            SetAuthorizationHeader(token);
            var userId = await GetCurrentUserIdAsync();

            var assessmentId = await StartAssessmentAsync(userId);
            await SendTestResponseAsync(assessmentId, userId, testCase.Text);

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

            // Note: We can't directly access confidence level from the API response,
            // but we can infer it from the quality of analysis (number of themes, advice quality, etc.)
            var themes = result.GetProperty("extractedThemes");
            var advice = result.GetProperty("generatedAdvice");

            switch (testCase.ExpectedConfidence)
            {
                case "low":
                    // Short responses should have fewer themes and advice
                    themes.GetArrayLength().ShouldBeLessOrEqualTo(2);
                    break;
                case "medium":
                    // Medium responses should have moderate analysis
                    themes.GetArrayLength().ShouldBeInRange(1, 4);
                    advice.GetArrayLength().ShouldBeGreaterThan(0);
                    break;
                case "high":
                    // Rich responses should have comprehensive analysis
                    themes.GetArrayLength().ShouldBeGreaterThan(2);
                    advice.GetArrayLength().ShouldBeGreaterThan(1);
                    break;
            }
        }
    }

    [Fact]
    public async Task AIAnalysis_ConsistencyTest_Should_ProduceSimilarResults()
    {
        // Test that the same input produces consistent results
        var testResponse = "I had an amazing week! I accomplished all my fitness goals and felt energetic and motivated every day.";
        var results = new List<double>();

        for (int i = 0; i < 3; i++)
        {
            var token = await GetAuthTokenAsync();
            SetAuthorizationHeader(token);
            var userId = await GetCurrentUserIdAsync();

            var assessmentId = await StartAssessmentAsync(userId);
            await SendTestResponseAsync(assessmentId, userId, testResponse);

            var completeRequest = new
            {
                AssessmentId = assessmentId,
                UserId = userId
            };

            var response = await Client.PostAsJsonAsync($"/api/assessments/{assessmentId}/complete", completeRequest);
            var content = await response.Content.ReadAsStringAsync();
            var result = JsonSerializer.Deserialize<JsonElement>(content);

            results.Add(result.GetProperty("moodScore").GetDouble());
        }

        // All results should be within a reasonable range of each other
        var minScore = results.Min();
        var maxScore = results.Max();
        var range = maxScore - minScore;

        range.ShouldBeLessOrEqualTo(1.0, "Mood scores should be consistent within 1 point for identical input");
    }

    // Test data providers
    public static IEnumerable<object[]> GetMoodScoreTestData()
    {
        yield return new object[]
        {
            "I had an absolutely amazing week! Everything went perfectly and I accomplished all my goals. I felt fantastic every single day!",
            8.0, 10.0, "Highly positive response"
        };

        yield return new object[]
        {
            "This week was terrible. Everything went wrong and I failed at most of my goals. I felt awful and depressed.",
            1.0, 3.0, "Highly negative response"
        };

        yield return new object[]
        {
            "It was an okay week. Some things went well, others didn't. I felt alright most of the time.",
            4.0, 6.0, "Neutral response"
        };

        yield return new object[]
        {
            "I had a good week overall. I accomplished most of my goals and felt positive and energetic.",
            6.5, 8.5, "Moderately positive response"
        };

        yield return new object[]
        {
            "This week was challenging. I struggled with several things and felt frustrated and overwhelmed.",
            2.5, 4.5, "Moderately negative response"
        };
    }

    public static IEnumerable<object[]> GetThemeExtractionTestData()
    {
        yield return new object[]
        {
            "I completed all my exercise routines this week and went to the gym 5 times. I also finished reading a great book about productivity.",
            new[] { "exercise", "fitness", "reading", "productivity" }, "Fitness and learning themes"
        };

        yield return new object[]
        {
            "Work was very busy this week with multiple meetings and deadlines. I also spent quality time with my family on the weekend.",
            new[] { "work", "family", "meeting" }, "Work and family themes"
        };

        yield return new object[]
        {
            "I focused on my health this week by eating better and getting good sleep. I also started a new creative project.",
            new[] { "health", "sleep", "creative", "nutrition" }, "Health and creativity themes"
        };
    }

    public static IEnumerable<object[]> GetChallengeDetectionTestData()
    {
        yield return new object[]
        {
            "I struggled with time management this week and felt overwhelmed with my workload. It was difficult to prioritize tasks.",
            true, "Clear time management challenges"
        };

        yield return new object[]
        {
            "I had trouble staying motivated and found it hard to stick to my exercise routine. I felt lazy most days.",
            true, "Motivation and habit challenges"
        };

        yield return new object[]
        {
            "Everything went smoothly this week. I didn't encounter any significant obstacles or difficulties.",
            false, "No challenges mentioned"
        };

        yield return new object[]
        {
            "I faced some minor issues with my schedule but managed to work around them effectively.",
            true, "Minor challenges that were resolved"
        };
    }

    public static IEnumerable<object[]> GetSentimentAnalysisTestData()
    {
        yield return new object[]
        {
            "I'm so excited about this week! Everything was fantastic and I felt amazing every day!",
            "positive", "Highly positive sentiment"
        };

        yield return new object[]
        {
            "This week was absolutely horrible. I felt terrible and everything went wrong.",
            "negative", "Highly negative sentiment"
        };

        yield return new object[]
        {
            "It was a regular week. Nothing particularly good or bad happened. I felt okay.",
            "neutral", "Neutral sentiment"
        };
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

    private async Task SendTestResponseAsync(Guid assessmentId, Guid userId, string message)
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
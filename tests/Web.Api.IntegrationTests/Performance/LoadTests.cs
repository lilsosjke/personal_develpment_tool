using System.Diagnostics;
using System.Text.Json;

namespace Web.Api.IntegrationTests.Performance;

public class LoadTests : IntegrationTestBase
{
    public LoadTests(WebApplicationFactory<Program> factory) : base(factory)
    {
    }

    [Fact]
    public async Task Dashboard_Should_Handle_Multiple_Concurrent_Requests()
    {
        // Setup user with data
        var token = await GetAuthTokenAsync();
        var userId = await GetCurrentUserIdAsync();

        // Create test data
        var setupTasks = new List<Task>();
        
        // Create notes
        for (int i = 1; i <= 20; i++)
        {
            var client = Factory.CreateClient();
            client.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
            
            var noteRequest = new
            {
                UserId = userId,
                Title = $"Load Test Note {i}",
                Content = $"Content for load test note {i}",
                Category = i % 2 == 0 ? "Personal" : "Work",
                Tags = new[] { "load", "test", $"note{i}" }
            };

            setupTasks.Add(client.PostAsJsonAsync("/notes", noteRequest));
        }

        // Create habits
        for (int i = 1; i <= 5; i++)
        {
            var client = Factory.CreateClient();
            client.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
            
            var habitRequest = new
            {
                UserId = userId,
                Name = $"Load Test Habit {i}",
                Description = $"Description for habit {i}",
                Frequency = 1, // Daily
                StartDate = DateTime.UtcNow.Date.AddDays(-i)
            };

            setupTasks.Add(client.PostAsJsonAsync("/habits", habitRequest));
        }

        await Task.WhenAll(setupTasks);

        // Test concurrent dashboard requests
        var concurrentRequests = new List<Task<(HttpResponseMessage response, long elapsedMs)>>();
        
        for (int i = 0; i < 50; i++)
        {
            concurrentRequests.Add(MakeDashboardRequestWithTiming(token, userId));
        }

        var results = await Task.WhenAll(concurrentRequests);

        // Verify all requests succeeded
        results.ShouldAllBe(result => result.response.StatusCode == HttpStatusCode.OK);

        // Verify performance (95% of requests should complete within 2 seconds)
        var responseTimes = results.Select(r => r.elapsedMs).OrderBy(t => t).ToList();
        var p95Index = (int)(responseTimes.Count * 0.95);
        var p95ResponseTime = responseTimes[p95Index];
        
        p95ResponseTime.ShouldBeLessThan(2000); // 95th percentile under 2 seconds

        // Verify average response time
        var averageResponseTime = responseTimes.Average();
        averageResponseTime.ShouldBeLessThan(1000); // Average under 1 second

        // Cleanup
        foreach (var result in results)
        {
            result.response.Dispose();
        }
    }

    [Fact]
    public async Task Notes_Pagination_Should_Handle_Large_Datasets_Efficiently()
    {
        // Setup
        var token = await GetAuthTokenAsync();
        var userId = await GetCurrentUserIdAsync();

        // Create large dataset (500 notes)
        var createTasks = new List<Task>();
        var batchSize = 50;
        
        for (int batch = 0; batch < 10; batch++)
        {
            var batchTasks = new List<Task>();
            
            for (int i = 1; i <= batchSize; i++)
            {
                var client = Factory.CreateClient();
                client.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
                
                var noteRequest = new
                {
                    UserId = userId,
                    Title = $"Large Dataset Note {batch * batchSize + i}",
                    Content = $"Content for note {batch * batchSize + i} with some searchable text and additional content to make it realistic",
                    Category = (batch * batchSize + i) % 4 switch
                    {
                        0 => "Personal",
                        1 => "Work", 
                        2 => "Learning",
                        _ => "Ideas"
                    },
                    Tags = new[] { "large", "dataset", $"batch{batch}", $"note{i}" }
                };

                batchTasks.Add(client.PostAsJsonAsync("/notes", noteRequest));
            }

            await Task.WhenAll(batchTasks);
            createTasks.AddRange(batchTasks);
        }

        // Test pagination performance across different pages
        var paginationTests = new List<Task<(int page, long elapsedMs, int noteCount)>>();
        
        for (int page = 1; page <= 10; page++)
        {
            paginationTests.Add(TestPaginationPerformance(token, userId, page, 50));
        }

        var paginationResults = await Task.WhenAll(paginationTests);

        // Verify all pagination requests succeeded and returned correct counts
        paginationResults.ShouldAllBe(result => result.noteCount == 50);
        
        // Verify pagination performance is consistent across pages
        var paginationTimes = paginationResults.Select(r => r.elapsedMs).ToList();
        var maxPaginationTime = paginationTimes.Max();
        var minPaginationTime = paginationTimes.Min();
        
        // Performance should be consistent (max shouldn't be more than 3x min)
        maxPaginationTime.ShouldBeLessThan(minPaginationTime * 3);
        
        // All pagination requests should complete quickly
        paginationTimes.ShouldAllBe(time => time < 1000); // Under 1 second

        // Test search performance on large dataset
        var searchStopwatch = Stopwatch.StartNew();
        var searchClient = Factory.CreateClient();
        searchClient.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
        
        var searchResponse = await searchClient.GetAsync($"/notes/search?userId={userId}&searchTerm=searchable&page=1&pageSize=20");
        searchStopwatch.Stop();
        
        searchResponse.StatusCode.ShouldBe(HttpStatusCode.OK);
        searchStopwatch.ElapsedMilliseconds.ShouldBeLessThan(1500); // Search should be fast even on large dataset

        var searchContent = await searchResponse.Content.ReadAsStringAsync();
        var searchResult = JsonSerializer.Deserialize<JsonElement>(searchContent);
        var searchNotes = searchResult.GetProperty("notes").EnumerateArray().ToList();
        
        searchNotes.Count.ShouldBeGreaterThan(0);
        searchNotes.ShouldAllBe(note => note.GetProperty("content").GetString()!.Contains("searchable"));
    }

    [Fact]
    public async Task Habit_Statistics_Should_Calculate_Efficiently_With_Large_History()
    {
        // Setup
        var token = await GetAuthTokenAsync();
        var userId = await GetCurrentUserIdAsync();

        // Create habit
        var client = Factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
        
        var habitRequest = new
        {
            UserId = userId,
            Name = "Performance Test Habit",
            Description = "Habit for testing statistics performance",
            Frequency = 1, // Daily
            StartDate = DateTime.UtcNow.Date.AddDays(-365) // Started a year ago
        };

        var habitResponse = await client.PostAsJsonAsync("/habits", habitRequest);
        var habitId = JsonSerializer.Deserialize<Guid>(await habitResponse.Content.ReadAsStringAsync());

        // Create large completion history (200 completions over the past year)
        var completionTasks = new List<Task>();
        var random = new Random();
        
        for (int i = 0; i < 200; i++)
        {
            var completionClient = Factory.CreateClient();
            completionClient.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
            
            var completionRequest = new
            {
                UserId = userId,
                Notes = $"Completion {i + 1} - performance test"
            };

            completionTasks.Add(completionClient.PostAsJsonAsync($"/habits/{habitId}/complete", completionRequest));
            
            // Add small delay to avoid overwhelming the system
            if (i % 10 == 0)
            {
                await Task.Delay(50);
            }
        }

        await Task.WhenAll(completionTasks);

        // Test statistics calculation performance
        var statsStopwatch = Stopwatch.StartNew();
        var statsClient = Factory.CreateClient();
        statsClient.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
        
        var statsResponse = await statsClient.GetAsync($"/habits/{habitId}/stats?userId={userId}");
        statsStopwatch.Stop();
        
        statsResponse.StatusCode.ShouldBe(HttpStatusCode.OK);
        statsStopwatch.ElapsedMilliseconds.ShouldBeLessThan(2000); // Statistics should calculate quickly

        var statsContent = await statsResponse.Content.ReadAsStringAsync();
        var stats = JsonSerializer.Deserialize<JsonElement>(statsContent);
        
        // Verify statistics are calculated correctly
        stats.GetProperty("totalCompletions").GetInt32().ShouldBeGreaterThan(100);
        stats.GetProperty("weeklyStats").GetArrayLength().ShouldBeGreaterThan(0);
        stats.GetProperty("monthlyStats").GetArrayLength().ShouldBeGreaterThan(0);
        stats.GetProperty("currentStreak").GetInt32().ShouldBeGreaterThanOrEqualTo(0);
        stats.GetProperty("longestStreak").GetInt32().ShouldBeGreaterThanOrEqualTo(0);
    }

    private async Task<(HttpResponseMessage response, long elapsedMs)> MakeDashboardRequestWithTiming(string token, Guid userId)
    {
        var client = Factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
        
        var stopwatch = Stopwatch.StartNew();
        var response = await client.GetAsync($"/dashboard?userId={userId}");
        stopwatch.Stop();
        
        return (response, stopwatch.ElapsedMilliseconds);
    }

    private async Task<(int page, long elapsedMs, int noteCount)> TestPaginationPerformance(string token, Guid userId, int page, int pageSize)
    {
        var client = Factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
        
        var stopwatch = Stopwatch.StartNew();
        var response = await client.GetAsync($"/notes?userId={userId}&page={page}&pageSize={pageSize}");
        stopwatch.Stop();
        
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        
        var content = await response.Content.ReadAsStringAsync();
        var result = JsonSerializer.Deserialize<JsonElement>(content);
        var noteCount = result.GetProperty("notes").GetArrayLength();
        
        return (page, stopwatch.ElapsedMilliseconds, noteCount);
    }
}
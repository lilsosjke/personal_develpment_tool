using Application.Abstractions.Data;
using Application.Abstractions.Services;
using Domain.Goals;
using SharedKernel;

namespace Infrastructure.Services;

public sealed class MockAiAssistantService : IAiAssistantService
{
    private readonly IGoalRepository _goalRepository;
    private readonly IProgressLogRepository _progressLogRepository;
    private readonly ISelfCheckRepository _selfCheckRepository;

    public MockAiAssistantService(
        IGoalRepository goalRepository,
        IProgressLogRepository progressLogRepository,
        ISelfCheckRepository selfCheckRepository)
    {
        _goalRepository = goalRepository;
        _progressLogRepository = progressLogRepository;
        _selfCheckRepository = selfCheckRepository;
    }

    public async Task<Result<string>> GetPersonalizedAdviceAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        // Collect user data
        List<Goal> goals = await _goalRepository.GetByUserIdAsync(userId, isActive: true, cancellationToken);
        List<ProgressLog> recentLogs = await GetRecentProgressLogsAsync(userId, cancellationToken);
        List<Domain.SelfChecks.SelfCheck> recentChecks = await _selfCheckRepository.GetByUserIdAsync(
            userId,
            DateTime.Today.AddDays(-7),
            DateTime.Today,
            cancellationToken);

        // Analyze patterns
        double completionRate = CalculateCompletionRate(recentLogs);
        double averageMood = CalculateAverageMood(recentChecks);

        // Generate advice based on patterns
        string advice = GenerateAdvice(completionRate, averageMood, goals.Count);

        return Result.Success(advice);
    }

    private async Task<List<ProgressLog>> GetRecentProgressLogsAsync(
        Guid userId,
        CancellationToken cancellationToken)
    {
        List<Goal> goals = await _goalRepository.GetByUserIdAsync(userId, isActive: true, cancellationToken);
        var allRecentLogs = new List<ProgressLog>();

        foreach (Goal goal in goals)
        {
            List<ProgressLog> logs = await _progressLogRepository.GetByGoalIdAsync(
                goal.Id,
                DateTime.Today.AddDays(-7),
                DateTime.Today,
                cancellationToken);
            allRecentLogs.AddRange(logs);
        }

        return allRecentLogs;
    }

    private double CalculateCompletionRate(List<ProgressLog> logs)
    {
        if (logs.Count == 0)
        {
            return 0.0;
        }

        int completedCount = 0;

        foreach (ProgressLog log in logs)
        {
            bool isCompleted = log.Value.Type == ProgressType.Boolean && log.Value.IsCompleted == true ||
                               log.Value.Type == ProgressType.Percentage && log.Value.PercentageCompleted >= 80;

            if (isCompleted)
            {
                completedCount++;
            }
        }

        return (double)completedCount / logs.Count;
    }

    private double CalculateAverageMood(List<Domain.SelfChecks.SelfCheck> checks)
    {
        if (checks.Count == 0)
        {
            return 3.0; // Neutral default
        }

        int totalMood = checks.Sum(static c => (int)c.Mood);
        return (double)totalMood / checks.Count;
    }

    private string GenerateAdvice(double completionRate, double averageMood, int activeGoals)
    {
        var advice = new List<string>();

        // Opening based on completion rate
        if (completionRate >= 0.8)
        {
            advice.Add("Excellent work! You're maintaining great consistency with your goals.");
        }
        else if (completionRate >= 0.5)
        {
            advice.Add("You're making solid progress! Keep up the momentum.");
        }
        else if (completionRate >= 0.3)
        {
            advice.Add("You're on the right track, but there's room for improvement.");
        }
        else
        {
            advice.Add("Let's get back on track. Remember, small steps lead to big changes.");
        }

        // Mood-based insights
        if (averageMood >= 4.0)
        {
            advice.Add("Your mood has been great this week - you're in a positive state to tackle your goals!");
        }
        else if (averageMood >= 3.0)
        {
            advice.Add("Your mood has been steady. Consider what activities boost your energy and motivation.");
        }
        else
        {
            advice.Add("Your mood has been lower recently. Be kind to yourself and focus on one small win today.");
        }

        // Goal count insights
        if (activeGoals == 0)
        {
            advice.Add("Start by creating your first goal. What's one thing you'd like to improve?");
        }
        else if (activeGoals > 5)
        {
            advice.Add($"You have {activeGoals} active goals. Consider focusing on 2-3 key priorities to avoid overwhelm.");
        }
        else
        {
            advice.Add($"You're tracking {activeGoals} goal{(activeGoals == 1 ? "" : "s")} - a manageable number for consistent progress.");
        }

        // Actionable suggestions based on completion rate
        if (completionRate < 0.5)
        {
            advice.Add("Try breaking your goals into smaller, more achievable daily tasks.");
            advice.Add("Set a specific time each day to work on your goals - consistency is key.");
        }
        else if (completionRate >= 0.8)
        {
            advice.Add("You're doing great! Consider setting a new challenge or expanding your goals.");
        }

        return string.Join("\n\n", advice);
    }
}

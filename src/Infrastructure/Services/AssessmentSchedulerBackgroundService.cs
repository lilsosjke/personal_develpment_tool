using Application.Abstractions.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Infrastructure.Services;

internal sealed class AssessmentSchedulerBackgroundService(
    IServiceProvider serviceProvider,
    ILogger<AssessmentSchedulerBackgroundService> logger)
    : BackgroundService
{
    private readonly TimeSpan _checkInterval = TimeSpan.FromHours(1); // Check every hour
    private readonly TimeSpan _dailyRunTime = TimeSpan.FromHours(9); // Run daily tasks at 9 AM UTC

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        logger.LogInformation("Assessment Scheduler Background Service started");

        while (!stoppingToken.IsCancellationToken)
        {
            try
            {
                await RunScheduledTasksAsync(stoppingToken);
                await Task.Delay(_checkInterval, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                logger.LogInformation("Assessment Scheduler Background Service is stopping");
                break;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error in Assessment Scheduler Background Service");

                // Wait before retrying to avoid rapid failure loops
                await Task.Delay(TimeSpan.FromMinutes(5), stoppingToken);
            }
        }
    }

    private async Task RunScheduledTasksAsync(CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;
        var currentTime = now.TimeOfDay;

        // Check if it's time to run daily tasks (within 1 hour window)
        var shouldRunDailyTasks = currentTime >= _dailyRunTime &&
                                 currentTime <= _dailyRunTime.Add(TimeSpan.FromHours(1));

        if (shouldRunDailyTasks && ShouldRunToday())
        {
            await RunDailyTasksAsync(cancellationToken);
        }

        // Run hourly tasks
        await RunHourlyTasksAsync(cancellationToken);
    }

    private async Task RunDailyTasksAsync(CancellationToken cancellationToken)
    {
        logger.LogInformation("Running daily assessment scheduler tasks");

        using var scope = serviceProvider.CreateScope();
        var schedulerService = scope.ServiceProvider.GetRequiredService<IAssessmentSchedulerService>();

        try
        {
            // Create weekly assessments (typically run on Mondays)
            if (DateTime.UtcNow.DayOfWeek == DayOfWeek.Monday)
            {
                await schedulerService.CreateWeeklyAssessmentsAsync(cancellationToken);
            }

            // Send notifications for pending assessments
            await schedulerService.SendAssessmentNotificationsAsync(cancellationToken);

            // Expire old assessments
            await schedulerService.ExpireOldAssessmentsAsync(cancellationToken);

            // Mark that we've run today
            MarkAsRunToday();

            logger.LogInformation("Daily assessment scheduler tasks completed successfully");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error running daily assessment scheduler tasks");
            throw;
        }
    }

    private async Task RunHourlyTasksAsync(CancellationToken cancellationToken)
    {
        // Currently no hourly tasks, but this is where they would go
        // For example: checking for overdue advice, sending reminders, etc.

        using var scope = serviceProvider.CreateScope();
        var schedulerService = scope.ServiceProvider.GetRequiredService<IAssessmentSchedulerService>();

        try
        {
            // Example: Expire old assessments more frequently
            await schedulerService.ExpireOldAssessmentsAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error running hourly assessment scheduler tasks");
            // Don't rethrow for hourly tasks to avoid stopping the service
        }
    }

    private static readonly Dictionary<DateTime, bool> _dailyRunTracker = new();

    private static bool ShouldRunToday()
    {
        var today = DateTime.UtcNow.Date;
        return !_dailyRunTracker.ContainsKey(today) || !_dailyRunTracker[today];
    }

    private static void MarkAsRunToday()
    {
        var today = DateTime.UtcNow.Date;
        _dailyRunTracker[today] = true;

        // Clean up old entries (keep only last 7 days)
        var cutoffDate = today.AddDays(-7);
        var keysToRemove = _dailyRunTracker.Keys.Where(date => date < cutoffDate).ToList();
        foreach (var key in keysToRemove)
        {
            _dailyRunTracker.Remove(key);
        }
    }

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        logger.LogInformation("Assessment Scheduler Background Service is stopping");
        await base.StopAsync(cancellationToken);
    }
}
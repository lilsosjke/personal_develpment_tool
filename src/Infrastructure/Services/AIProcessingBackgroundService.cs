using Application.Abstractions.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Infrastructure.Services;

internal sealed class AIProcessingBackgroundService(
    IServiceProvider serviceProvider,
    ILogger<AIProcessingBackgroundService> logger)
    : BackgroundService
{
    private readonly TimeSpan _processingInterval = TimeSpan.FromMinutes(5); // Process every 5 minutes
    private readonly TimeSpan _retryInterval = TimeSpan.FromMinutes(30); // Retry failed tasks every 30 minutes
    private readonly TimeSpan _cleanupInterval = TimeSpan.FromHours(6); // Cleanup every 6 hours

    private DateTime _lastRetryRun = DateTime.MinValue;
    private DateTime _lastCleanupRun = DateTime.MinValue;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        logger.LogInformation("AI Processing Background Service started");

        // Wait a bit before starting to allow the application to fully initialize
        await Task.Delay(TimeSpan.FromSeconds(30), stoppingToken);

        while (!stoppingToken.IsCancellationToken)
        {
            try
            {
                await RunProcessingCycleAsync(stoppingToken);
                await Task.Delay(_processingInterval, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                logger.LogInformation("AI Processing Background Service is stopping");
                break;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error in AI Processing Background Service");

                // Wait before retrying to avoid rapid failure loops
                await Task.Delay(TimeSpan.FromMinutes(2), stoppingToken);
            }
        }
    }

    private async Task RunProcessingCycleAsync(CancellationToken cancellationToken)
    {
        using var scope = serviceProvider.CreateScope();
        var aiProcessingService = scope.ServiceProvider.GetRequiredService<IAIProcessingService>();

        var now = DateTime.UtcNow;

        try
        {
            // Always process pending analysis
            await ProcessPendingAnalysisAsync(aiProcessingService, cancellationToken);

            // Generate pending advice
            await GeneratePendingAdviceAsync(aiProcessingService, cancellationToken);

            // Run retry logic periodically
            if (now - _lastRetryRun >= _retryInterval)
            {
                await RetryFailedProcessingAsync(aiProcessingService, cancellationToken);
                _lastRetryRun = now;
            }

            // Run cleanup tasks periodically
            if (now - _lastCleanupRun >= _cleanupInterval)
            {
                await RunCleanupTasksAsync(aiProcessingService, cancellationToken);
                _lastCleanupRun = now;
            }
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error during AI processing cycle");
            throw;
        }
    }

    private async Task ProcessPendingAnalysisAsync(IAIProcessingService aiProcessingService, CancellationToken cancellationToken)
    {
        try
        {
            var pendingCount = await aiProcessingService.GetPendingAnalysisCountAsync(cancellationToken);

            if (pendingCount > 0)
            {
                logger.LogInformation("Processing {PendingCount} assessments pending AI analysis", pendingCount);
                await aiProcessingService.ProcessPendingAnalysisAsync(cancellationToken);
            }
            else
            {
                logger.LogDebug("No assessments pending AI analysis");
            }
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error processing pending analysis");
            throw;
        }
    }

    private async Task GeneratePendingAdviceAsync(IAIProcessingService aiProcessingService, CancellationToken cancellationToken)
    {
        try
        {
            logger.LogDebug("Generating pending advice");
            await aiProcessingService.GeneratePendingAdviceAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error generating pending advice");
            // Don't rethrow - this is not critical
        }
    }

    private async Task RetryFailedProcessingAsync(IAIProcessingService aiProcessingService, CancellationToken cancellationToken)
    {
        try
        {
            logger.LogInformation("Running retry cycle for failed AI processing tasks");
            await aiProcessingService.RetryFailedProcessingAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error during retry processing");
            // Don't rethrow - this is not critical
        }
    }

    private async Task RunCleanupTasksAsync(IAIProcessingService aiProcessingService, CancellationToken cancellationToken)
    {
        try
        {
            logger.LogInformation("Running AI processing cleanup tasks");

            // Process expired advice
            await aiProcessingService.ProcessExpiredAdviceAsync(cancellationToken);

            logger.LogDebug("AI processing cleanup tasks completed");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error during cleanup tasks");
            // Don't rethrow - this is not critical
        }
    }

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        logger.LogInformation("AI Processing Background Service is stopping");

        // Try to finish current processing cycle gracefully
        try
        {
            using var scope = serviceProvider.CreateScope();
            var aiProcessingService = scope.ServiceProvider.GetRequiredService<IAIProcessingService>();

            // Get pending count for logging
            var pendingCount = await aiProcessingService.GetPendingAnalysisCountAsync(cancellationToken);
            if (pendingCount > 0)
            {
                logger.LogWarning("Stopping AI Processing Service with {PendingCount} assessments still pending analysis",
                    pendingCount);
            }
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error during graceful shutdown");
        }

        await base.StopAsync(cancellationToken);
    }
}
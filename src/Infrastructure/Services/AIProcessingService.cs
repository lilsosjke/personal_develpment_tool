using Application.Abstractions.AI;
using Application.Abstractions.Data;
using Application.Abstractions.Services;
using Domain.Assessments;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Infrastructure.Services;

internal sealed class AIProcessingService(
    IApplicationDbContext context,
    IAIAnalysisService aiAnalysisService,
    INotificationService notificationService,
    ILogger<AIProcessingService> logger)
    : IAIProcessingService
{
    public async Task ProcessPendingAnalysisAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            logger.LogInformation("Starting AI processing for pending assessments");

            // Get assessments that are completed but not yet analyzed
            var pendingAssessments = await context.WeeklyAssessments
                .Include(a => a.Messages)
                .Where(a => a.Status == AssessmentStatus.Completed && a.Analysis == null)
                .OrderBy(a => a.CompletedAt)
                .Take(10) // Process in batches to avoid overwhelming the system
                .ToListAsync(cancellationToken);

            var processedCount = 0;
            var failedCount = 0;

            foreach (var assessment in pendingAssessments)
            {
                try
                {
                    var success = await ProcessAssessmentAsync(assessment.Id, cancellationToken);
                    if (success)
                    {
                        processedCount++;
                    }
                    else
                    {
                        failedCount++;
                    }
                }
                catch (Exception ex)
                {
                    logger.LogError(ex, "Failed to process assessment {AssessmentId}", assessment.Id);
                    failedCount++;
                }
            }

            logger.LogInformation("AI processing completed. Processed: {ProcessedCount}, Failed: {FailedCount}",
                processedCount, failedCount);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error during AI processing of pending assessments");
            throw;
        }
    }

    public async Task<bool> ProcessAssessmentAsync(Guid assessmentId, CancellationToken cancellationToken = default)
    {
        try
        {
            logger.LogDebug("Processing assessment {AssessmentId} for AI analysis", assessmentId);

            var assessment = await context.WeeklyAssessments
                .Include(a => a.Messages)
                .Include(a => a.Analysis)
                .SingleOrDefaultAsync(a => a.Id == assessmentId, cancellationToken);

            if (assessment == null)
            {
                logger.LogWarning("Assessment {AssessmentId} not found", assessmentId);
                return false;
            }

            if (assessment.Status != AssessmentStatus.Completed)
            {
                logger.LogWarning("Assessment {AssessmentId} is not completed (Status: {Status})",
                    assessmentId, assessment.Status);
                return false;
            }

            if (assessment.Analysis != null)
            {
                logger.LogDebug("Assessment {AssessmentId} already has analysis", assessmentId);
                return true; // Already processed
            }

            // Perform AI analysis
            var analysisResult = await aiAnalysisService.AnalyzeResponsesAsync(assessment.Messages, cancellationToken);

            // Create analysis with correct assessment ID
            var analysis = AssessmentAnalysis.Create(
                assessment.Id,
                analysisResult.MoodScore,
                analysisResult.ConfidenceLevel,
                analysisResult.ExtractedThemes,
                analysisResult.Challenges,
                analysisResult.Achievements,
                analysisResult.Sentiment);

            // Generate advice
            var advice = await aiAnalysisService.GenerateAdviceAsync(analysis, assessment.Id, cancellationToken);

            // Update assessment with analysis and advice
            assessment.CompleteAssessment(analysis, advice);

            // Add entities to context
            context.AssessmentAnalyses.Add(analysis);
            context.GeneratedAdvice.AddRange(advice);

            await context.SaveChangesAsync(cancellationToken);

            // Send notification
            await notificationService.SendAssessmentCompletedAsync(assessment.UserId, assessment, cancellationToken);

            if (advice.Any())
            {
                await notificationService.SendAdviceGeneratedAsync(assessment.UserId, advice, cancellationToken);
            }

            logger.LogInformation("Successfully processed assessment {AssessmentId} with {AdviceCount} advice items",
                assessmentId, advice.Count);

            return true;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to process assessment {AssessmentId}", assessmentId);
            return false;
        }
    }

    public async Task GeneratePendingAdviceAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            logger.LogInformation("Generating advice for assessments without advice");

            // Get assessments that have analysis but no advice
            var assessmentsNeedingAdvice = await context.WeeklyAssessments
                .Include(a => a.Analysis)
                .Include(a => a.Advice)
                .Where(a => a.Analysis != null && !a.Advice.Any())
                .Take(5) // Process in smaller batches
                .ToListAsync(cancellationToken);

            var generatedCount = 0;

            foreach (var assessment in assessmentsNeedingAdvice)
            {
                try
                {
                    var advice = await aiAnalysisService.GenerateAdviceAsync(
                        assessment.Analysis!,
                        assessment.Id,
                        cancellationToken);

                    if (advice.Any())
                    {
                        context.GeneratedAdvice.AddRange(advice);
                        generatedCount++;

                        logger.LogDebug("Generated {AdviceCount} advice items for assessment {AssessmentId}",
                            advice.Count, assessment.Id);
                    }
                }
                catch (Exception ex)
                {
                    logger.LogError(ex, "Failed to generate advice for assessment {AssessmentId}", assessment.Id);
                }
            }

            if (generatedCount > 0)
            {
                await context.SaveChangesAsync(cancellationToken);
            }

            logger.LogInformation("Advice generation completed for {GeneratedCount} assessments", generatedCount);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error during advice generation");
            throw;
        }
    }

    public async Task ProcessExpiredAdviceAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            logger.LogInformation("Processing expired advice items");

            var now = DateTime.UtcNow;

            var expiredAdvice = await context.GeneratedAdvice
                .Where(a => a.Status == AdviceStatus.Active &&
                           a.TaskDueDate.HasValue &&
                           a.TaskDueDate.Value < now)
                .ToListAsync(cancellationToken);

            var expiredCount = 0;

            foreach (var advice in expiredAdvice)
            {
                advice.ExpireIfOverdue();
                expiredCount++;
            }

            if (expiredCount > 0)
            {
                await context.SaveChangesAsync(cancellationToken);
            }

            logger.LogInformation("Processed {ExpiredCount} expired advice items", expiredCount);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error processing expired advice");
            throw;
        }
    }

    public async Task RetryFailedProcessingAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            logger.LogInformation("Retrying failed AI processing tasks");

            // Get assessments that have been completed for more than 1 hour but still don't have analysis
            var retryThreshold = DateTime.UtcNow.AddHours(-1);

            var failedAssessments = await context.WeeklyAssessments
                .Include(a => a.Messages)
                .Where(a => a.Status == AssessmentStatus.Completed &&
                           a.Analysis == null &&
                           a.CompletedAt.HasValue &&
                           a.CompletedAt.Value < retryThreshold)
                .OrderBy(a => a.CompletedAt)
                .Take(3) // Limit retries to avoid overwhelming the system
                .ToListAsync(cancellationToken);

            var retriedCount = 0;

            foreach (var assessment in failedAssessments)
            {
                try
                {
                    logger.LogInformation("Retrying AI processing for assessment {AssessmentId}", assessment.Id);

                    var success = await ProcessAssessmentAsync(assessment.Id, cancellationToken);
                    if (success)
                    {
                        retriedCount++;
                    }
                }
                catch (Exception ex)
                {
                    logger.LogError(ex, "Retry failed for assessment {AssessmentId}", assessment.Id);
                }
            }

            logger.LogInformation("Retry processing completed. Successfully retried: {RetriedCount}", retriedCount);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error during retry processing");
            throw;
        }
    }

    public async Task<int> GetPendingAnalysisCountAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            return await context.WeeklyAssessments
                .CountAsync(a => a.Status == AssessmentStatus.Completed && a.Analysis == null, cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error getting pending analysis count");
            throw;
        }
    }
}
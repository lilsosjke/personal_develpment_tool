using Application.Abstractions.Data;
using Application.Abstractions.Services;
using Domain.Assessments;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Infrastructure.Services;

internal sealed class AssessmentSchedulerService(
    IApplicationDbContext context,
    ILogger<AssessmentSchedulerService> logger)
    : IAssessmentSchedulerService
{
    public async Task CreateWeeklyAssessmentsAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            logger.LogInformation("Starting weekly assessment creation process");

            var currentWeekStart = GetCurrentWeekStart();
            
            // Get all active users
            var activeUsers = await context.Users
                .Where(u => true) // Add any user filtering logic here if needed
                .Select(u => u.Id)
                .ToListAsync(cancellationToken);

            var createdCount = 0;
            var skippedCount = 0;

            foreach (var userId in activeUsers)
            {
                var created = await CreateAssessmentForUserAsync(userId, currentWeekStart, cancellationToken);
                if (created)
                {
                    createdCount++;
                }
                else
                {
                    skippedCount++;
                }
            }

            await context.SaveChangesAsync(cancellationToken);

            logger.LogInformation("Weekly assessment creation completed. Created: {CreatedCount}, Skipped: {SkippedCount}", 
                createdCount, skippedCount);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred during weekly assessment creation");
            throw;
        }
    }

    public async Task SendAssessmentNotificationsAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            logger.LogInformation("Starting assessment notification process");

            var currentWeekStart = GetCurrentWeekStart();
            var reminderThreshold = DateTime.UtcNow.AddDays(-3); // Send reminders after 3 days

            // Get assessments that need reminders
            var pendingAssessments = await context.WeeklyAssessments
                .Where(a => a.Status == AssessmentStatus.Pending && 
                           a.WeekStartDate == currentWeekStart &&
                           a.CreatedAt <= reminderThreshold)
                .ToListAsync(cancellationToken);

            var notificationCount = 0;

            foreach (var assessment in pendingAssessments)
            {
                // Here you would integrate with your notification system
                // For now, we'll just log the notification
                logger.LogInformation("Sending assessment reminder to user {UserId} for week {WeekStart}", 
                    assessment.UserId, assessment.WeekStartDate);
                
                notificationCount++;
            }

            logger.LogInformation("Assessment notification process completed. Sent {NotificationCount} notifications", 
                notificationCount);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred during assessment notification process");
            throw;
        }
    }

    public async Task ExpireOldAssessmentsAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            logger.LogInformation("Starting assessment expiration process");

            var expirationDate = DateTime.UtcNow.Date.AddDays(-14); // Expire after 2 weeks

            var expiredAssessments = await context.WeeklyAssessments
                .Where(a => (a.Status == AssessmentStatus.Pending || a.Status == AssessmentStatus.InProgress) &&
                           a.WeekStartDate < expirationDate)
                .ToListAsync(cancellationToken);

            var expiredCount = 0;

            foreach (var assessment in expiredAssessments)
            {
                assessment.ExpireAssessment();
                expiredCount++;
                
                logger.LogDebug("Expired assessment {AssessmentId} for user {UserId}", 
                    assessment.Id, assessment.UserId);
            }

            if (expiredCount > 0)
            {
                await context.SaveChangesAsync(cancellationToken);
            }

            logger.LogInformation("Assessment expiration process completed. Expired {ExpiredCount} assessments", 
                expiredCount);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred during assessment expiration process");
            throw;
        }
    }

    public async Task<bool> CreateAssessmentForUserAsync(Guid userId, DateTime weekStartDate, CancellationToken cancellationToken = default)
    {
        try
        {
            // Check if user already has an assessment for this week
            var existingAssessment = await context.WeeklyAssessments
                .AsNoTracking()
                .AnyAsync(a => a.UserId == userId && a.WeekStartDate.Date == weekStartDate.Date, cancellationToken);

            if (existingAssessment)
            {
                logger.LogDebug("Assessment already exists for user {UserId} and week {WeekStart}", userId, weekStartDate);
                return false;
            }

            // Validate week start date
            if (weekStartDate.DayOfWeek != DayOfWeek.Monday)
            {
                logger.LogWarning("Invalid week start date {WeekStart} for user {UserId} - not a Monday", weekStartDate, userId);
                return false;
            }

            // Create new assessment
            var assessment = WeeklyAssessment.Create(userId, weekStartDate);
            
            context.WeeklyAssessments.Add(assessment);

            logger.LogDebug("Created assessment {AssessmentId} for user {UserId} and week {WeekStart}", 
                assessment.Id, userId, weekStartDate);

            return true;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error creating assessment for user {UserId} and week {WeekStart}", userId, weekStartDate);
            throw;
        }
    }

    public async Task<bool> UserNeedsAssessmentAsync(Guid userId, DateTime weekStartDate, CancellationToken cancellationToken = default)
    {
        try
        {
            var hasAssessment = await context.WeeklyAssessments
                .AsNoTracking()
                .AnyAsync(a => a.UserId == userId && a.WeekStartDate.Date == weekStartDate.Date, cancellationToken);

            return !hasAssessment;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error checking if user {UserId} needs assessment for week {WeekStart}", userId, weekStartDate);
            throw;
        }
    }

    private static DateTime GetCurrentWeekStart()
    {
        var today = DateTime.UtcNow.Date;
        var daysFromMonday = (int)today.DayOfWeek - (int)DayOfWeek.Monday;
        
        // Handle Sunday (DayOfWeek.Sunday = 0)
        if (daysFromMonday < 0)
        {
            daysFromMonday += 7;
        }

        return today.AddDays(-daysFromMonday);
    }
}
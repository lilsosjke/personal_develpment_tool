using Domain.Assessments;

namespace Application.Abstractions.Services;

public interface INotificationService
{
    /// <summary>
    /// Sends a notification to remind user about pending assessment
    /// </summary>
    Task SendAssessmentReminderAsync(Guid userId, WeeklyAssessment assessment, CancellationToken cancellationToken = default);

    /// <summary>
    /// Sends a notification when assessment is completed
    /// </summary>
    Task SendAssessmentCompletedAsync(Guid userId, WeeklyAssessment assessment, CancellationToken cancellationToken = default);

    /// <summary>
    /// Sends a notification when new advice is generated
    /// </summary>
    Task SendAdviceGeneratedAsync(Guid userId, List<GeneratedAdvice> advice, CancellationToken cancellationToken = default);

    /// <summary>
    /// Sends a notification when advice is about to expire
    /// </summary>
    Task SendAdviceExpiringAsync(Guid userId, List<GeneratedAdvice> expiringAdvice, CancellationToken cancellationToken = default);
}
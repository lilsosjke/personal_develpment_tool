namespace Application.Abstractions.Services;

public interface IAssessmentSchedulerService
{
    /// <summary>
    /// Creates weekly assessments for all users who need them
    /// </summary>
    Task CreateWeeklyAssessmentsAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Sends notifications for pending assessments
    /// </summary>
    Task SendAssessmentNotificationsAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Expires old assessments that haven't been completed
    /// </summary>
    Task ExpireOldAssessmentsAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Creates an assessment for a specific user and week
    /// </summary>
    Task<bool> CreateAssessmentForUserAsync(Guid userId, DateTime weekStartDate, CancellationToken cancellationToken = default);

    /// <summary>
    /// Checks if a user needs an assessment for the current week
    /// </summary>
    Task<bool> UserNeedsAssessmentAsync(Guid userId, DateTime weekStartDate, CancellationToken cancellationToken = default);
}
namespace Application.Abstractions.Services;

public interface IAIProcessingService
{
    /// <summary>
    /// Processes assessments that are ready for AI analysis
    /// </summary>
    Task ProcessPendingAnalysisAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Processes a specific assessment for AI analysis
    /// </summary>
    Task<bool> ProcessAssessmentAsync(Guid assessmentId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Generates advice for assessments that have been analyzed but don't have advice yet
    /// </summary>
    Task GeneratePendingAdviceAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Processes expired advice items
    /// </summary>
    Task ProcessExpiredAdviceAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Retries failed AI processing tasks
    /// </summary>
    Task RetryFailedProcessingAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets the count of assessments pending analysis
    /// </summary>
    Task<int> GetPendingAnalysisCountAsync(CancellationToken cancellationToken = default);
}
using System.Security.Claims;
using Application.Abstractions.Messaging;
using Application.Goals.Delete;
using Application.Goals.GetGoalById;
using Application.Goals.GetGoalStatistics;
using Application.Progress.GetProgressHistory;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Web.Api.Pages.Goals;

[Authorize]
public class DetailsModel : PageModel
{
    private readonly IQueryHandler<GetGoalByIdQuery, GoalResponse> _getGoalHandler;
    private readonly IQueryHandler<GetGoalStatisticsQuery, GoalStatisticsResponse> _getStatsHandler;
    private readonly IQueryHandler<GetProgressHistoryQuery, List<ProgressLogResponse>> _getProgressHandler;
    private readonly ICommandHandler<DeleteGoalCommand> _deleteGoalHandler;
    private readonly ILogger<DetailsModel> _logger;

    public DetailsModel(
        IQueryHandler<GetGoalByIdQuery, GoalResponse> getGoalHandler,
        IQueryHandler<GetGoalStatisticsQuery, GoalStatisticsResponse> getStatsHandler,
        IQueryHandler<GetProgressHistoryQuery, List<ProgressLogResponse>> getProgressHandler,
        ICommandHandler<DeleteGoalCommand> deleteGoalHandler,
        ILogger<DetailsModel> logger)
    {
        _getGoalHandler = getGoalHandler;
        _getStatsHandler = getStatsHandler;
        _getProgressHandler = getProgressHandler;
        _deleteGoalHandler = deleteGoalHandler;
        _logger = logger;
    }

    public GoalResponse Goal { get; set; } = default!;
    public GoalStatisticsResponse Statistics { get; set; } = default!;
    public List<ProgressLogResponse> RecentProgressLogs { get; set; } = new();

    public async Task<IActionResult> OnGetAsync(Guid id)
    {
        string? userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

        if (string.IsNullOrEmpty(userIdClaim) || !Guid.TryParse(userIdClaim, out Guid userId))
        {
            _logger.LogWarning("User ID claim not found or invalid");
            return RedirectToPage("/Account/Login");
        }

        // Get goal details
        var goalQuery = new GetGoalByIdQuery(id);
        SharedKernel.Result<GoalResponse> goalResult = await _getGoalHandler.Handle(goalQuery, CancellationToken.None);

        if (goalResult.IsFailure)
        {
            _logger.LogError("Failed to retrieve goal: {Error}", goalResult.Error);
            return RedirectToPage("/Goals/Index");
        }

        Goal = goalResult.Value;

        // Verify the goal belongs to the current user
        if (Goal.UserId != userId)
        {
            _logger.LogWarning("User {UserId} attempted to view goal {GoalId} belonging to another user", userId, id);
            return RedirectToPage("/Goals/Index");
        }

        // Get goal statistics
        var statsQuery = new GetGoalStatisticsQuery(id);
        SharedKernel.Result<GoalStatisticsResponse> statsResult = await _getStatsHandler.Handle(statsQuery, CancellationToken.None);

        if (statsResult.IsSuccess)
        {
            Statistics = statsResult.Value;
        }
        else
        {
            _logger.LogWarning("Failed to retrieve goal statistics: {Error}", statsResult.Error);
            // Create default statistics if query fails
            Statistics = new GoalStatisticsResponse
            {
                GoalId = id,
                TotalLogs = 0,
                CompletedLogs = 0,
                CompletionRate = 0,
                CurrentStreak = 0,
                LongestStreak = 0,
                LastLogDate = null
            };
        }

        // Get recent progress logs (last 10)
        var progressQuery = new GetProgressHistoryQuery(id);
        SharedKernel.Result<List<ProgressLogResponse>> progressResult = await _getProgressHandler.Handle(progressQuery, CancellationToken.None);

        if (progressResult.IsSuccess)
        {
            RecentProgressLogs = progressResult.Value
                .OrderByDescending(p => p.LogDate)
                .Take(10)
                .ToList();
        }
        else
        {
            _logger.LogWarning("Failed to retrieve progress logs: {Error}", progressResult.Error);
            RecentProgressLogs = new List<ProgressLogResponse>();
        }

        return Page();
    }

    public async Task<IActionResult> OnPostDeleteAsync(Guid goalId)
    {
        string? userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

        if (string.IsNullOrEmpty(userIdClaim) || !Guid.TryParse(userIdClaim, out Guid userId))
        {
            _logger.LogWarning("User ID claim not found or invalid");
            return RedirectToPage("/Account/Login");
        }

        var command = new DeleteGoalCommand
        {
            GoalId = goalId,
            UserId = userId
        };

        SharedKernel.Result result = await _deleteGoalHandler.Handle(command, CancellationToken.None);

        if (result.IsFailure)
        {
            _logger.LogError("Failed to delete goal: {Error}", result.Error);
            TempData["ErrorMessage"] = result.Error.Description;
            return RedirectToPage("/Goals/Details", new { id = goalId });
        }

        _logger.LogInformation("Goal {GoalId} deleted successfully", goalId);
        TempData["SuccessMessage"] = "Goal deleted successfully";

        return RedirectToPage("/Goals/Index");
    }
}

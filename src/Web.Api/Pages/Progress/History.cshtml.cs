using System.Security.Claims;
using Application.Abstractions.Messaging;
using Application.Goals.GetGoalById;
using Application.Progress.GetProgressHistory;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Web.Api.Pages.Progress;

[Authorize]
public class HistoryModel : PageModel
{
    private readonly IQueryHandler<GetProgressHistoryQuery, List<ProgressLogResponse>> _progressHandler;
    private readonly IQueryHandler<GetGoalByIdQuery, GoalResponse> _goalHandler;
    private readonly ILogger<HistoryModel> _logger;

    public HistoryModel(
        IQueryHandler<GetProgressHistoryQuery, List<ProgressLogResponse>> progressHandler,
        IQueryHandler<GetGoalByIdQuery, GoalResponse> goalHandler,
        ILogger<HistoryModel> logger)
    {
        _progressHandler = progressHandler;
        _goalHandler = goalHandler;
        _logger = logger;
    }

    public List<ProgressLogResponse> ProgressLogs { get; set; } = [];
    public GoalResponse? Goal { get; set; }

    [BindProperty(SupportsGet = true)]
    public Guid GoalId { get; set; }

    [BindProperty(SupportsGet = true)]
    public DateTime? StartDate { get; set; }

    [BindProperty(SupportsGet = true)]
    public DateTime? EndDate { get; set; }

    public async Task<IActionResult> OnGetAsync()
    {
        string? userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

        if (string.IsNullOrEmpty(userIdClaim) || !Guid.TryParse(userIdClaim, out Guid userId))
        {
            _logger.LogWarning("User ID claim not found or invalid");
            return RedirectToPage("/Account/Login");
        }

        // If no goal ID is provided, show empty state
        if (GoalId == Guid.Empty)
        {
            return Page();
        }

        // Get goal details
        var goalQuery = new GetGoalByIdQuery(GoalId);
        SharedKernel.Result<GoalResponse> goalResult = await _goalHandler.Handle(goalQuery, CancellationToken.None);

        if (goalResult.IsFailure)
        {
            _logger.LogError("Failed to retrieve goal: {Error}", goalResult.Error);
            ModelState.AddModelError(string.Empty, "Goal not found.");
            return Page();
        }

        Goal = goalResult.Value;

        // Verify the goal belongs to the current user
        if (Goal.UserId != userId)
        {
            _logger.LogWarning("User {UserId} attempted to access goal {GoalId} belonging to another user", userId, GoalId);
            return RedirectToPage("/Goals/Index");
        }

        // Get progress history
        var progressQuery = new GetProgressHistoryQuery(GoalId, StartDate, EndDate);
        SharedKernel.Result<List<ProgressLogResponse>> progressResult = await _progressHandler.Handle(progressQuery, CancellationToken.None);

        if (progressResult.IsFailure)
        {
            _logger.LogError("Failed to retrieve progress history: {Error}", progressResult.Error);
            ModelState.AddModelError(string.Empty, "Failed to load progress history. Please try again.");
            return Page();
        }

        ProgressLogs = progressResult.Value;

        return Page();
    }
}

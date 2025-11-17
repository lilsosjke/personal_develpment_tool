using System.Security.Claims;
using Application.Abstractions.Messaging;
using Application.Goals.GetUserGoals;
using Application.Progress.GetProgressHistory;
using Application.SelfChecks.GetLatestSelfCheck;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Web.Api.Pages;

[Authorize]
public class IndexModel : PageModel
{
    private readonly IQueryHandler<GetUserGoalsQuery, List<GoalResponse>> _goalsHandler;
    private readonly IQueryHandler<GetProgressHistoryQuery, List<ProgressLogResponse>> _progressHandler;
    private readonly IQueryHandler<GetLatestSelfCheckQuery, SelfCheckResponse?> _selfCheckHandler;
    private readonly ILogger<IndexModel> _logger;

    public IndexModel(
        IQueryHandler<GetUserGoalsQuery, List<GoalResponse>> goalsHandler,
        IQueryHandler<GetProgressHistoryQuery, List<ProgressLogResponse>> progressHandler,
        IQueryHandler<GetLatestSelfCheckQuery, SelfCheckResponse?> selfCheckHandler,
        ILogger<IndexModel> logger)
    {
        _goalsHandler = goalsHandler;
        _progressHandler = progressHandler;
        _selfCheckHandler = selfCheckHandler;
        _logger = logger;
    }

    public List<GoalResponse> ActiveGoals { get; set; } = new();
    public List<ProgressLogResponse> RecentProgressLogs { get; set; } = new();
    public SelfCheckResponse? LatestSelfCheck { get; set; }
    public int TotalActiveGoals { get; set; }
    public int TotalCompletedToday { get; set; }

    public async Task<IActionResult> OnGetAsync()
    {
        string? userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

        if (string.IsNullOrEmpty(userIdClaim) || !Guid.TryParse(userIdClaim, out Guid userId))
        {
            _logger.LogWarning("User ID claim not found or invalid");
            return RedirectToPage("/Account/Login");
        }

        // Fetch active goals
        var goalsQuery = new GetUserGoalsQuery(userId, IsActive: true);
        SharedKernel.Result<List<GoalResponse>> goalsResult = await _goalsHandler.Handle(goalsQuery, CancellationToken.None);

        if (goalsResult.IsFailure)
        {
            _logger.LogError("Failed to retrieve goals: {Error}", goalsResult.Error);
        }
        else
        {
            ActiveGoals = goalsResult.Value.Take(5).ToList(); // Show top 5 active goals
            TotalActiveGoals = goalsResult.Value.Count;
        }

        // Fetch recent progress logs (last 7 days) for active goals
        if (ActiveGoals.Any())
        {
            var recentLogs = new List<ProgressLogResponse>();
            DateTime startDate = DateTime.Today.AddDays(-7);

            foreach (GoalResponse goal in ActiveGoals.Take(3)) // Get progress for top 3 goals
            {
                var progressQuery = new GetProgressHistoryQuery(goal.Id, startDate, DateTime.Today);
                SharedKernel.Result<List<ProgressLogResponse>> progressResult = await _progressHandler.Handle(progressQuery, CancellationToken.None);

                if (progressResult.IsSuccess)
                {
                    recentLogs.AddRange(progressResult.Value);
                }
            }

            RecentProgressLogs = recentLogs
                .OrderByDescending(p => p.LogDate)
                .Take(5)
                .ToList();

            // Count completed logs today
            TotalCompletedToday = recentLogs
                .Count(p => p.LogDate.Date == DateTime.Today &&
                           (p.ProgressValue.Contains("100%") || p.ProgressValue.Contains("Completed")));
        }

        // Fetch latest self-check
        var selfCheckQuery = new GetLatestSelfCheckQuery(userId);
        SharedKernel.Result<SelfCheckResponse?> selfCheckResult = await _selfCheckHandler.Handle(selfCheckQuery, CancellationToken.None);

        if (selfCheckResult.IsSuccess)
        {
            LatestSelfCheck = selfCheckResult.Value;
        }

        return Page();
    }
}

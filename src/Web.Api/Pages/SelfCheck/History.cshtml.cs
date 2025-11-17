using System.Security.Claims;
using Application.Abstractions.Messaging;
using Application.SelfChecks.GetSelfCheckHistory;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Web.Api.Pages.SelfCheck;

[Authorize]
public class HistoryModel : PageModel
{
    private readonly IQueryHandler<GetSelfCheckHistoryQuery, List<SelfCheckResponse>> _queryHandler;
    private readonly ILogger<HistoryModel> _logger;

    public HistoryModel(
        IQueryHandler<GetSelfCheckHistoryQuery, List<SelfCheckResponse>> queryHandler,
        ILogger<HistoryModel> logger)
    {
        _queryHandler = queryHandler;
        _logger = logger;
    }

    public List<SelfCheckResponse> SelfChecks { get; set; } = [];

    [BindProperty(SupportsGet = true)]
    public DateTime? StartDate { get; set; }

    [BindProperty(SupportsGet = true)]
    public DateTime? EndDate { get; set; }

    public double AverageMood { get; set; }
    public double AverageMotivation { get; set; }
    public double AverageEnergy { get; set; }

    public async Task<IActionResult> OnGetAsync()
    {
        string? userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

        if (string.IsNullOrEmpty(userIdClaim) || !Guid.TryParse(userIdClaim, out Guid userId))
        {
            _logger.LogWarning("User ID claim not found or invalid");
            return RedirectToPage("/Account/Login");
        }

        // Get self-check history
        var query = new GetSelfCheckHistoryQuery(userId, StartDate, EndDate);
        SharedKernel.Result<List<SelfCheckResponse>> result = await _queryHandler.Handle(query, CancellationToken.None);

        if (result.IsFailure)
        {
            _logger.LogError("Failed to retrieve self-check history: {Error}", result.Error);
            ModelState.AddModelError(string.Empty, "Failed to load self-check history. Please try again.");
            return Page();
        }

        SelfChecks = result.Value;

        // Calculate averages
        if (SelfChecks.Any())
        {
            AverageMood = SelfChecks.Average(s => (int)s.Mood);
            AverageMotivation = SelfChecks.Average(s => (int)s.Motivation);
            AverageEnergy = SelfChecks.Average(s => (int)s.Energy);
        }

        return Page();
    }
}

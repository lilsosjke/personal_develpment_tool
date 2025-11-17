using System.Security.Claims;
using Application.Abstractions.Messaging;
using Application.Goals.GetUserGoals;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Web.Api.Pages.Goals;

[Authorize]
public class IndexModel : PageModel
{
    private readonly IQueryHandler<GetUserGoalsQuery, List<GoalResponse>> _handler;
    private readonly ILogger<IndexModel> _logger;

    public IndexModel(
        IQueryHandler<GetUserGoalsQuery, List<GoalResponse>> handler,
        ILogger<IndexModel> logger)
    {
        _handler = handler;
        _logger = logger;
    }

    public List<GoalResponse> Goals { get; set; } = new();

    [BindProperty(SupportsGet = true)]
    public string? StatusFilter { get; set; }

    public async Task<IActionResult> OnGetAsync()
    {
        string? userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

        if (string.IsNullOrEmpty(userIdClaim) || !Guid.TryParse(userIdClaim, out Guid userId))
        {
            _logger.LogWarning("User ID claim not found or invalid");
            return RedirectToPage("/Account/Login");
        }

        // Determine filter based on StatusFilter parameter
        bool? isActiveFilter = StatusFilter switch
        {
            "active" => true,
            "inactive" => false,
            _ => null
        };

        var query = new GetUserGoalsQuery(userId, isActiveFilter);
        SharedKernel.Result<List<GoalResponse>> result = await _handler.Handle(query, CancellationToken.None);

        if (result.IsFailure)
        {
            _logger.LogError("Failed to retrieve goals: {Error}", result.Error);
            ModelState.AddModelError(string.Empty, "Failed to load goals. Please try again.");
            return Page();
        }

        Goals = result.Value;

        return Page();
    }
}

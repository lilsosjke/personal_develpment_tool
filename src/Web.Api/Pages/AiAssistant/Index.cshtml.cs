using System.Security.Claims;
using Application.Abstractions.Messaging;
using Application.AiAssistant.GetAiAdvice;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Web.Api.Pages.AiAssistant;

[Authorize]
public class IndexModel : PageModel
{
    private readonly IQueryHandler<GetAiAdviceQuery, AiAdviceResponse> _queryHandler;
    private readonly ILogger<IndexModel> _logger;

    public IndexModel(
        IQueryHandler<GetAiAdviceQuery, AiAdviceResponse> queryHandler,
        ILogger<IndexModel> logger)
    {
        _queryHandler = queryHandler;
        _logger = logger;
    }

    public string Advice { get; set; } = string.Empty;
    public DateTime GeneratedAt { get; set; }
    public List<string> KeyInsights { get; set; } = [];
    public bool IsLoading { get; set; }

    public async Task<IActionResult> OnGetAsync()
    {
        string? userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

        if (string.IsNullOrEmpty(userIdClaim) || !Guid.TryParse(userIdClaim, out Guid userId))
        {
            _logger.LogWarning("User ID claim not found or invalid");
            return RedirectToPage("/Account/Login");
        }

        IsLoading = true;

        // Get AI advice
        var query = new GetAiAdviceQuery(userId);
        SharedKernel.Result<AiAdviceResponse> result = await _queryHandler.Handle(query, CancellationToken.None);

        if (result.IsFailure)
        {
            _logger.LogError("Failed to retrieve AI advice: {Error}", result.Error);
            ModelState.AddModelError(string.Empty, "Failed to generate AI advice. Please try again.");
            IsLoading = false;
            return Page();
        }

        Advice = result.Value.Advice;
        GeneratedAt = result.Value.GeneratedAt;
        KeyInsights = result.Value.KeyInsights;
        IsLoading = false;

        return Page();
    }
}

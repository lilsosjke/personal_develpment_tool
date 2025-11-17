using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Application.Abstractions.Messaging;
using Application.Goals.GetUserGoals;
using Application.Progress.LogProgress;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Web.Api.Pages.Progress;

[Authorize]
public class LogModel : PageModel
{
    private readonly ICommandHandler<LogProgressCommand, Guid> _commandHandler;
    private readonly IQueryHandler<GetUserGoalsQuery, List<GoalResponse>> _queryHandler;
    private readonly ILogger<LogModel> _logger;

    public LogModel(
        ICommandHandler<LogProgressCommand, Guid> commandHandler,
        IQueryHandler<GetUserGoalsQuery, List<GoalResponse>> queryHandler,
        ILogger<LogModel> logger)
    {
        _commandHandler = commandHandler;
        _queryHandler = queryHandler;
        _logger = logger;
    }

    [BindProperty]
    public InputModel Input { get; set; } = default!;

    public List<GoalResponse> Goals { get; set; } = [];

    public class InputModel
    {
        [Required(ErrorMessage = "Please select a goal")]
        public Guid GoalId { get; set; }

        [Required(ErrorMessage = "Log date is required")]
        [DataType(DataType.Date)]
        public DateTime LogDate { get; set; } = DateTime.Today;

        public bool? IsCompleted { get; set; }

        [Range(0, 100, ErrorMessage = "Percentage must be between 0 and 100")]
        public int? PercentageCompleted { get; set; }

        [StringLength(500, ErrorMessage = "Notes cannot exceed 500 characters")]
        public string? Notes { get; set; }
    }

    public async Task<IActionResult> OnGetAsync(Guid? goalId)
    {
        string? userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

        if (string.IsNullOrEmpty(userIdClaim) || !Guid.TryParse(userIdClaim, out Guid userId))
        {
            _logger.LogWarning("User ID claim not found or invalid");
            return RedirectToPage("/Account/Login");
        }

        // Load active goals for the dropdown
        var query = new GetUserGoalsQuery(userId, IsActive: true);
        SharedKernel.Result<List<GoalResponse>> result = await _queryHandler.Handle(query, CancellationToken.None);

        if (result.IsFailure)
        {
            _logger.LogError("Failed to retrieve goals: {Error}", result.Error);
            ModelState.AddModelError(string.Empty, "Failed to load goals. Please try again.");
            return Page();
        }

        Goals = result.Value;

        // Initialize input with default values
        Input = new InputModel
        {
            LogDate = DateTime.Today,
            GoalId = goalId ?? Guid.Empty
        };

        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        string? userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

        if (string.IsNullOrEmpty(userIdClaim) || !Guid.TryParse(userIdClaim, out Guid userId))
        {
            _logger.LogWarning("User ID claim not found or invalid");
            return RedirectToPage("/Account/Login");
        }

        // Validate that at least one progress value is provided
        if (!Input.IsCompleted.HasValue && !Input.PercentageCompleted.HasValue)
        {
            ModelState.AddModelError(string.Empty, "Please provide either a completion status or percentage.");
        }

        // Validate that both are not provided
        if (Input.IsCompleted.HasValue && Input.PercentageCompleted.HasValue)
        {
            ModelState.AddModelError(string.Empty, "Please provide either completion status or percentage, not both.");
        }

        if (!ModelState.IsValid)
        {
            // Reload goals for the dropdown
            var query = new GetUserGoalsQuery(userId, IsActive: true);
            SharedKernel.Result<List<GoalResponse>> goalsResult = await _queryHandler.Handle(query, CancellationToken.None);

            if (goalsResult.IsSuccess)
            {
                Goals = goalsResult.Value;
            }

            return Page();
        }

        var command = new LogProgressCommand
        {
            GoalId = Input.GoalId,
            UserId = userId,
            LogDate = Input.LogDate,
            IsCompleted = Input.IsCompleted,
            PercentageCompleted = Input.PercentageCompleted,
            Notes = Input.Notes
        };

        SharedKernel.Result<Guid> result = await _commandHandler.Handle(command, CancellationToken.None);

        if (result.IsFailure)
        {
            _logger.LogError("Failed to log progress: {Error}", result.Error);
            ModelState.AddModelError(string.Empty, result.Error.Description);

            // Reload goals for the dropdown
            var query = new GetUserGoalsQuery(userId, IsActive: true);
            SharedKernel.Result<List<GoalResponse>> goalsResult = await _queryHandler.Handle(query, CancellationToken.None);

            if (goalsResult.IsSuccess)
            {
                Goals = goalsResult.Value;
            }

            return Page();
        }

        _logger.LogInformation("Progress logged successfully with ID: {ProgressLogId}", result.Value);

        return RedirectToPage("/Goals/Details", new { id = Input.GoalId });
    }
}

using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Application.Abstractions.Messaging;
using Application.Goals.GetGoalById;
using Application.Goals.Update;
using Domain.Goals;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Web.Api.Pages.Goals;

[Authorize]
public class EditModel : PageModel
{
    private readonly IQueryHandler<GetGoalByIdQuery, GoalResponse> _getGoalHandler;
    private readonly ICommandHandler<UpdateGoalCommand> _updateGoalHandler;
    private readonly ILogger<EditModel> _logger;

    public EditModel(
        IQueryHandler<GetGoalByIdQuery, GoalResponse> getGoalHandler,
        ICommandHandler<UpdateGoalCommand> updateGoalHandler,
        ILogger<EditModel> logger)
    {
        _getGoalHandler = getGoalHandler;
        _updateGoalHandler = updateGoalHandler;
        _logger = logger;
    }

    [BindProperty]
    public InputModel Input { get; set; } = default!;

    public class InputModel
    {
        public Guid GoalId { get; set; }

        [Required(ErrorMessage = "Title is required")]
        [StringLength(200, ErrorMessage = "Title cannot exceed 200 characters")]
        public string Title { get; set; } = string.Empty;

        [StringLength(1000, ErrorMessage = "Description cannot exceed 1000 characters")]
        public string Description { get; set; } = string.Empty;

        [Required(ErrorMessage = "Category is required")]
        public GoalCategory Category { get; set; }

        [Required(ErrorMessage = "Frequency is required")]
        public GoalFrequency Frequency { get; set; }
    }

    public async Task<IActionResult> OnGetAsync(Guid id)
    {
        string? userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

        if (string.IsNullOrEmpty(userIdClaim) || !Guid.TryParse(userIdClaim, out Guid userId))
        {
            _logger.LogWarning("User ID claim not found or invalid");
            return RedirectToPage("/Account/Login");
        }

        var query = new GetGoalByIdQuery(id);
        SharedKernel.Result<GoalResponse> result = await _getGoalHandler.Handle(query, CancellationToken.None);

        if (result.IsFailure)
        {
            _logger.LogError("Failed to retrieve goal: {Error}", result.Error);
            return RedirectToPage("/Goals/Index");
        }

        GoalResponse goal = result.Value;

        // Verify the goal belongs to the current user
        if (goal.UserId != userId)
        {
            _logger.LogWarning("User {UserId} attempted to edit goal {GoalId} belonging to another user", userId, id);
            return RedirectToPage("/Goals/Index");
        }

        Input = new InputModel
        {
            GoalId = goal.Id,
            Title = goal.Title,
            Description = goal.Description,
            Category = goal.Category,
            Frequency = goal.Frequency
        };

        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid)
        {
            return Page();
        }

        string? userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

        if (string.IsNullOrEmpty(userIdClaim) || !Guid.TryParse(userIdClaim, out Guid userId))
        {
            _logger.LogWarning("User ID claim not found or invalid");
            return RedirectToPage("/Account/Login");
        }

        var command = new UpdateGoalCommand
        {
            GoalId = Input.GoalId,
            UserId = userId,
            Title = Input.Title,
            Description = Input.Description,
            Category = Input.Category,
            Frequency = Input.Frequency
        };

        SharedKernel.Result result = await _updateGoalHandler.Handle(command, CancellationToken.None);

        if (result.IsFailure)
        {
            _logger.LogError("Failed to update goal: {Error}", result.Error);
            ModelState.AddModelError(string.Empty, result.Error.Description);
            return Page();
        }

        _logger.LogInformation("Goal {GoalId} updated successfully", Input.GoalId);

        return RedirectToPage("/Goals/Details", new { id = Input.GoalId });
    }
}

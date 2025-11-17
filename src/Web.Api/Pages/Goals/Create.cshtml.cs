using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Application.Abstractions.Messaging;
using Application.Goals.Create;
using Domain.Goals;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Web.Api.Pages.Goals;

[Authorize]
public class CreateModel : PageModel
{
    private readonly ICommandHandler<CreateGoalCommand, Guid> _handler;
    private readonly ILogger<CreateModel> _logger;

    public CreateModel(
        ICommandHandler<CreateGoalCommand, Guid> handler,
        ILogger<CreateModel> logger)
    {
        _handler = handler;
        _logger = logger;
    }

    [BindProperty]
    public InputModel Input { get; set; } = default!;

    public class InputModel
    {
        [Required(ErrorMessage = "Title is required")]
        [StringLength(200, ErrorMessage = "Title cannot exceed 200 characters")]
        public string Title { get; set; } = string.Empty;

        [StringLength(1000, ErrorMessage = "Description cannot exceed 1000 characters")]
        public string Description { get; set; } = string.Empty;

        [Required(ErrorMessage = "Category is required")]
        public GoalCategory Category { get; set; }

        [Required(ErrorMessage = "Frequency is required")]
        public GoalFrequency Frequency { get; set; }

        [Required(ErrorMessage = "Start date is required")]
        [DataType(DataType.Date)]
        public DateTime StartDate { get; set; } = DateTime.Today;
    }

    public void OnGet()
    {
        // Initialize with default values
        Input = new InputModel
        {
            StartDate = DateTime.Today
        };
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

        var command = new CreateGoalCommand
        {
            UserId = userId,
            Title = Input.Title,
            Description = Input.Description,
            Category = Input.Category,
            Frequency = Input.Frequency,
            StartDate = Input.StartDate
        };

        SharedKernel.Result<Guid> result = await _handler.Handle(command, CancellationToken.None);

        if (result.IsFailure)
        {
            _logger.LogError("Failed to create goal: {Error}", result.Error);
            ModelState.AddModelError(string.Empty, result.Error.Description);
            return Page();
        }

        _logger.LogInformation("Goal created successfully with ID: {GoalId}", result.Value);

        return RedirectToPage("/Goals/Index");
    }
}

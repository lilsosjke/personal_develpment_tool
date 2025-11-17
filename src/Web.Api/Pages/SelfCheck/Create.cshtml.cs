using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Application.Abstractions.Messaging;
using Application.SelfChecks.Create;
using Domain.SelfChecks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Web.Api.Pages.SelfCheck;

[Authorize]
public class CreateModel : PageModel
{
    private readonly ICommandHandler<CreateSelfCheckCommand, Guid> _commandHandler;
    private readonly ILogger<CreateModel> _logger;

    public CreateModel(
        ICommandHandler<CreateSelfCheckCommand, Guid> commandHandler,
        ILogger<CreateModel> logger)
    {
        _commandHandler = commandHandler;
        _logger = logger;
    }

    [BindProperty]
    public InputModel Input { get; set; } = default!;

    public class InputModel
    {
        [Required(ErrorMessage = "Check date is required")]
        [DataType(DataType.Date)]
        public DateTime CheckDate { get; set; } = DateTime.Today;

        [Required(ErrorMessage = "Please select your mood level")]
        [Range(1, 5, ErrorMessage = "Please select a valid mood level")]
        public MoodLevel Mood { get; set; }

        [Required(ErrorMessage = "Please select your motivation level")]
        [Range(1, 5, ErrorMessage = "Please select a valid motivation level")]
        public MotivationLevel Motivation { get; set; }

        [Required(ErrorMessage = "Please select your energy level")]
        [Range(1, 5, ErrorMessage = "Please select a valid energy level")]
        public EnergyLevel Energy { get; set; }

        [StringLength(500, ErrorMessage = "Notes cannot exceed 500 characters")]
        public string? Notes { get; set; }
    }

    public IActionResult OnGet()
    {
        // Initialize input with default values
        Input = new InputModel
        {
            CheckDate = DateTime.Today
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

        if (!ModelState.IsValid)
        {
            return Page();
        }

        var command = new CreateSelfCheckCommand
        {
            UserId = userId,
            CheckDate = Input.CheckDate,
            Mood = Input.Mood,
            Motivation = Input.Motivation,
            Energy = Input.Energy,
            Notes = Input.Notes
        };

        SharedKernel.Result<Guid> result = await _commandHandler.Handle(command, CancellationToken.None);

        if (result.IsFailure)
        {
            _logger.LogError("Failed to create self-check: {Error}", result.Error);

            // Handle duplicate entry error specifically
            if (result.Error.Code == "SelfCheck.DuplicateEntry")
            {
                ModelState.AddModelError(string.Empty, "You have already recorded a self-check for this date. Please choose a different date or view your history.");
            }
            else
            {
                ModelState.AddModelError(string.Empty, result.Error.Description);
            }

            return Page();
        }

        _logger.LogInformation("Self-check created successfully with ID: {SelfCheckId}", result.Value);

        TempData["SuccessMessage"] = "Self-check saved successfully!";
        return RedirectToPage("/SelfCheck/History");
    }
}

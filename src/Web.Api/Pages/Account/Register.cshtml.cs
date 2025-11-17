using System.ComponentModel.DataAnnotations;
using Application.Abstractions.Messaging;
using Application.Users.Register;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Web.Api.Pages.Account;

public class RegisterModel : PageModel
{
    private readonly ICommandHandler<RegisterUserCommand, Guid> _handler;
    private readonly ILogger<RegisterModel> _logger;

    public RegisterModel(ICommandHandler<RegisterUserCommand, Guid> handler, ILogger<RegisterModel> logger)
    {
        _handler = handler;
        _logger = logger;
    }

    [BindProperty]
    public InputModel Input { get; set; } = default!;

    public class InputModel
    {
        [Required]
        [EmailAddress]
        [Display(Name = "Email")]
        public string Email { get; set; } = string.Empty;

        [Required]
        [Display(Name = "First Name")]
        public string FirstName { get; set; } = string.Empty;

        [Required]
        [Display(Name = "Last Name")]
        public string LastName { get; set; } = string.Empty;

        [Required]
        [StringLength(100, ErrorMessage = "The {0} must be at least {2} and at max {1} characters long.", MinimumLength = 6)]
        [DataType(DataType.Password)]
        [Display(Name = "Password")]
        public string Password { get; set; } = string.Empty;

        [DataType(DataType.Password)]
        [Display(Name = "Confirm Password")]
        [Compare("Password", ErrorMessage = "The password and confirmation password do not match.")]
        public string ConfirmPassword { get; set; } = string.Empty;
    }

    public void OnGet()
    {
        // Page initialization - no additional logic needed
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid)
        {
            return Page();
        }

        RegisterUserCommand command = new(
            Input.Email,
            Input.FirstName,
            Input.LastName,
            Input.Password);

        SharedKernel.Result<Guid> result = await _handler.Handle(command, CancellationToken.None);

        if (result.IsFailure)
        {
            ModelState.AddModelError(string.Empty, result.Error.Description);
            return Page();
        }

        _logger.LogInformation("User {Email} registered successfully with ID {UserId}", Input.Email, result.Value);

        return RedirectToPage("/Account/Login");
    }
}

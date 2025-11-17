using FluentValidation;

namespace Application.Goals.Create;

public class CreateGoalCommandValidator : AbstractValidator<CreateGoalCommand>
{
    public CreateGoalCommandValidator()
    {
        RuleFor(c => c.UserId).NotEmpty();
        RuleFor(c => c.Title).NotEmpty().MaximumLength(200);
        RuleFor(c => c.Description).MaximumLength(1000);
        RuleFor(c => c.Category).IsInEnum();
        RuleFor(c => c.Frequency).IsInEnum();
        RuleFor(c => c.StartDate).GreaterThanOrEqualTo(DateTime.Today.AddYears(-1));
    }
}

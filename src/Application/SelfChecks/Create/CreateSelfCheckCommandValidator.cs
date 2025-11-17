using FluentValidation;

namespace Application.SelfChecks.Create;

public class CreateSelfCheckCommandValidator : AbstractValidator<CreateSelfCheckCommand>
{
    public CreateSelfCheckCommandValidator()
    {
        RuleFor(c => c.UserId).NotEmpty();
        RuleFor(c => c.CheckDate).NotEmpty();
        RuleFor(c => c.Mood).IsInEnum();
        RuleFor(c => c.Motivation).IsInEnum();
        RuleFor(c => c.Energy).IsInEnum();
        RuleFor(c => c.Notes).MaximumLength(500);
    }
}

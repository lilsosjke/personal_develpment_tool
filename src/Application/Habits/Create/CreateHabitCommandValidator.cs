using FluentValidation;

namespace Application.Habits.Create;

public class CreateHabitCommandValidator : AbstractValidator<CreateHabitCommand>
{
    public CreateHabitCommandValidator()
    {
        RuleFor(c => c.UserId).NotEmpty();

        RuleFor(c => c.Name)
            .NotEmpty()
            .MaximumLength(100);

        RuleFor(c => c.Description)
            .MaximumLength(500);

        RuleFor(c => c.Frequency)
            .IsInEnum()
            .WithMessage("Invalid frequency. Valid values are: Daily, Weekly, Monthly");

        RuleFor(c => c.StartDate)
            .GreaterThanOrEqualTo(DateTime.Today.AddYears(-1))
            .When(c => c.StartDate.HasValue)
            .WithMessage("Start date cannot be more than 1 year in the past");
    }
}
using FluentValidation;

namespace Application.Habits.Update;

public class UpdateHabitCommandValidator : AbstractValidator<UpdateHabitCommand>
{
    public UpdateHabitCommandValidator()
    {
        RuleFor(c => c.HabitId).NotEmpty();
        RuleFor(c => c.UserId).NotEmpty();

        RuleFor(c => c.Name)
            .NotEmpty()
            .MaximumLength(100);

        RuleFor(c => c.Description)
            .MaximumLength(500);

        RuleFor(c => c.Frequency)
            .IsInEnum()
            .WithMessage("Invalid frequency. Valid values are: Daily, Weekly, Monthly");
    }
}
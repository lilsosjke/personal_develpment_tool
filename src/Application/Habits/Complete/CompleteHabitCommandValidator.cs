using FluentValidation;

namespace Application.Habits.Complete;

public class CompleteHabitCommandValidator : AbstractValidator<CompleteHabitCommand>
{
    public CompleteHabitCommandValidator()
    {
        RuleFor(c => c.HabitId).NotEmpty();
        RuleFor(c => c.UserId).NotEmpty();

        RuleFor(c => c.Notes)
            .MaximumLength(500)
            .When(c => !string.IsNullOrEmpty(c.Notes));
    }
}
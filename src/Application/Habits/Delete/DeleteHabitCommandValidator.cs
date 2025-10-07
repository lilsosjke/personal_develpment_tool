using FluentValidation;

namespace Application.Habits.Delete;

public class DeleteHabitCommandValidator : AbstractValidator<DeleteHabitCommand>
{
    public DeleteHabitCommandValidator()
    {
        RuleFor(c => c.HabitId).NotEmpty();
        RuleFor(c => c.UserId).NotEmpty();
    }
}
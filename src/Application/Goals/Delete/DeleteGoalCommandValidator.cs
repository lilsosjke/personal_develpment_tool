using FluentValidation;

namespace Application.Goals.Delete;

public class DeleteGoalCommandValidator : AbstractValidator<DeleteGoalCommand>
{
    public DeleteGoalCommandValidator()
    {
        RuleFor(c => c.GoalId).NotEmpty();
        RuleFor(c => c.UserId).NotEmpty();
    }
}

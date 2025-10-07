using FluentValidation;

namespace Application.Habits.Get;

public class GetHabitsQueryValidator : AbstractValidator<GetHabitsQuery>
{
    public GetHabitsQueryValidator()
    {
        RuleFor(q => q.UserId).NotEmpty();
    }
}
using FluentValidation;

namespace Application.Habits.GetStats;

public class GetHabitStatsQueryValidator : AbstractValidator<GetHabitStatsQuery>
{
    public GetHabitStatsQueryValidator()
    {
        RuleFor(q => q.HabitId).NotEmpty();
        RuleFor(q => q.UserId).NotEmpty();
    }
}
using FluentValidation;

namespace Application.Habits.GetDashboard;

public class GetDashboardQueryValidator : AbstractValidator<GetDashboardQuery>
{
    public GetDashboardQueryValidator()
    {
        RuleFor(q => q.UserId).NotEmpty();
    }
}
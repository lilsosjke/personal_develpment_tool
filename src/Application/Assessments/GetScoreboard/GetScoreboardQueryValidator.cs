using FluentValidation;

namespace Application.Assessments.GetScoreboard;

public class GetScoreboardQueryValidator : AbstractValidator<GetScoreboardQuery>
{
    public GetScoreboardQueryValidator()
    {
        RuleFor(q => q.UserId).NotEmpty();

        RuleFor(q => q.WeeksBack)
            .GreaterThan(0)
            .WithMessage("Weeks back must be greater than 0")
            .LessThanOrEqualTo(52)
            .WithMessage("Cannot retrieve data for more than 52 weeks back");
    }
}
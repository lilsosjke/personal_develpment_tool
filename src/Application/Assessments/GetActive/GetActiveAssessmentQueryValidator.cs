using FluentValidation;

namespace Application.Assessments.GetActive;

public class GetActiveAssessmentQueryValidator : AbstractValidator<GetActiveAssessmentQuery>
{
    public GetActiveAssessmentQueryValidator()
    {
        RuleFor(q => q.UserId).NotEmpty();
    }
}
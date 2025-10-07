using FluentValidation;

namespace Application.Assessments.GetHistory;

public class GetAssessmentHistoryQueryValidator : AbstractValidator<GetAssessmentHistoryQuery>
{
    public GetAssessmentHistoryQueryValidator()
    {
        RuleFor(q => q.UserId).NotEmpty();

        RuleFor(q => q.Page)
            .GreaterThan(0)
            .WithMessage("Page number must be greater than 0");

        RuleFor(q => q.PageSize)
            .GreaterThan(0)
            .WithMessage("Page size must be greater than 0")
            .LessThanOrEqualTo(100)
            .WithMessage("Page size cannot exceed 100");
    }
}
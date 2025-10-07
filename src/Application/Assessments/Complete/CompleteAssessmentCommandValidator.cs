using FluentValidation;

namespace Application.Assessments.Complete;

public class CompleteAssessmentCommandValidator : AbstractValidator<CompleteAssessmentCommand>
{
    public CompleteAssessmentCommandValidator()
    {
        RuleFor(c => c.AssessmentId).NotEmpty();
        RuleFor(c => c.UserId).NotEmpty();
    }
}
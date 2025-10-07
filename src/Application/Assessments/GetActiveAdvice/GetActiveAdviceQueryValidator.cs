using FluentValidation;

namespace Application.Assessments.GetActiveAdvice;

public class GetActiveAdviceQueryValidator : AbstractValidator<GetActiveAdviceQuery>
{
    public GetActiveAdviceQueryValidator()
    {
        RuleFor(q => q.UserId).NotEmpty();

        RuleFor(q => q.Category)
            .IsInEnum()
            .When(q => q.Category.HasValue)
            .WithMessage("Invalid advice category");
    }
}
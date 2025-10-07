using FluentValidation;

namespace Application.Assessments.GetAdviceHistory;

public class GetAdviceHistoryQueryValidator : AbstractValidator<GetAdviceHistoryQuery>
{
    public GetAdviceHistoryQueryValidator()
    {
        RuleFor(q => q.UserId).NotEmpty();

        RuleFor(q => q.Status)
            .IsInEnum()
            .When(q => q.Status.HasValue)
            .WithMessage("Invalid advice status");

        RuleFor(q => q.Category)
            .IsInEnum()
            .When(q => q.Category.HasValue)
            .WithMessage("Invalid advice category");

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
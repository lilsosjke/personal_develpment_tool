using FluentValidation;

namespace Application.Progress.LogProgress;

public class LogProgressCommandValidator : AbstractValidator<LogProgressCommand>
{
    public LogProgressCommandValidator()
    {
        RuleFor(c => c.GoalId).NotEmpty();
        RuleFor(c => c.UserId).NotEmpty();
        RuleFor(c => c.LogDate).LessThanOrEqualTo(DateTime.Today);
        RuleFor(c => c.PercentageCompleted)
            .InclusiveBetween(0, 100)
            .When(x => x.PercentageCompleted.HasValue);
        RuleFor(c => c)
            .Must(x => x.IsCompleted.HasValue || x.PercentageCompleted.HasValue)
            .WithMessage("Either IsCompleted or PercentageCompleted must be provided");
        RuleFor(c => c.Notes).MaximumLength(500);
    }
}

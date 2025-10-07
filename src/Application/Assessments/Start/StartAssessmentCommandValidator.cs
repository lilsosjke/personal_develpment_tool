using FluentValidation;

namespace Application.Assessments.Start;

public class StartAssessmentCommandValidator : AbstractValidator<StartAssessmentCommand>
{
    public StartAssessmentCommandValidator()
    {
        RuleFor(c => c.UserId).NotEmpty();

        RuleFor(c => c.WeekStartDate)
            .NotEmpty()
            .Must(BeValidWeekStartDate)
            .WithMessage("Week start date must be a Monday and not more than 4 weeks in the past or in the future");
    }

    private static bool BeValidWeekStartDate(DateTime weekStartDate)
    {
        // Must be a Monday
        if (weekStartDate.DayOfWeek != DayOfWeek.Monday)
            return false;

        var today = DateTime.UtcNow.Date;
        var daysDifference = (weekStartDate.Date - today).TotalDays;

        // Not more than 4 weeks in the past or 1 week in the future
        return daysDifference >= -28 && daysDifference <= 7;
    }
}
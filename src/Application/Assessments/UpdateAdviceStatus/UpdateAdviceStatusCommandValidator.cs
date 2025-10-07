using FluentValidation;
using Domain.Assessments;

namespace Application.Assessments.UpdateAdviceStatus;

public class UpdateAdviceStatusCommandValidator : AbstractValidator<UpdateAdviceStatusCommand>
{
    public UpdateAdviceStatusCommandValidator()
    {
        RuleFor(c => c.AdviceId).NotEmpty();
        RuleFor(c => c.UserId).NotEmpty();

        RuleFor(c => c.Status)
            .IsInEnum()
            .WithMessage("Invalid advice status")
            .Must(BeValidStatusTransition)
            .WithMessage("Invalid status transition - only Completed and Dismissed are allowed");

        RuleFor(c => c.CompletionNotes)
            .MaximumLength(500)
            .When(c => !string.IsNullOrEmpty(c.CompletionNotes))
            .WithMessage("Completion notes cannot exceed 500 characters");
    }

    private static bool BeValidStatusTransition(AdviceStatus status)
    {
        // Only allow transitions to Completed or Dismissed
        return status == AdviceStatus.Completed || status == AdviceStatus.Dismissed;
    }
}
using FluentValidation;

namespace Application.Assessments.SendMessage;

public class SendMessageCommandValidator : AbstractValidator<SendMessageCommand>
{
    public SendMessageCommandValidator()
    {
        RuleFor(c => c.AssessmentId).NotEmpty();
        RuleFor(c => c.UserId).NotEmpty();

        RuleFor(c => c.Message)
            .NotEmpty()
            .WithMessage("Message content cannot be empty")
            .MaximumLength(2000)
            .WithMessage("Message content cannot exceed 2000 characters")
            .MinimumLength(1)
            .WithMessage("Message must contain at least 1 character");
    }
}
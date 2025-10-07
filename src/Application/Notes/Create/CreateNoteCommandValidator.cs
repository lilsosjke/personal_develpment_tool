using Domain.Notes;
using FluentValidation;

namespace Application.Notes.Create;

public class CreateNoteCommandValidator : AbstractValidator<CreateNoteCommand>
{
    public CreateNoteCommandValidator()
    {
        RuleFor(c => c.UserId).NotEmpty();

        RuleFor(c => c.Title)
            .NotEmpty()
            .MaximumLength(200);

        RuleFor(c => c.Content)
            .NotEmpty();

        RuleFor(c => c.Category)
            .NotEmpty()
            .Must(NoteCategory.IsValid)
            .WithMessage("Invalid category. Valid categories are: Personal, Work, Learning, Ideas");

        RuleFor(c => c.Tags)
            .Must(tags => tags.Count <= 10)
            .WithMessage("Maximum 10 tags allowed");
    }
}
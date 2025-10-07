using Domain.Notes;
using FluentValidation;

namespace Application.Notes.Update;

public class UpdateNoteCommandValidator : AbstractValidator<UpdateNoteCommand>
{
    public UpdateNoteCommandValidator()
    {
        RuleFor(c => c.NoteId).NotEmpty();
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
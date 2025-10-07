using FluentValidation;

namespace Application.Notes.Delete;

public class DeleteNoteCommandValidator : AbstractValidator<DeleteNoteCommand>
{
    public DeleteNoteCommandValidator()
    {
        RuleFor(c => c.NoteId).NotEmpty();
        RuleFor(c => c.UserId).NotEmpty();
    }
}
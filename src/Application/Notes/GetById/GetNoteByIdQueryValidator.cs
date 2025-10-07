using FluentValidation;

namespace Application.Notes.GetById;

public class GetNoteByIdQueryValidator : AbstractValidator<GetNoteByIdQuery>
{
    public GetNoteByIdQueryValidator()
    {
        RuleFor(q => q.NoteId).NotEmpty();
        RuleFor(q => q.UserId).NotEmpty();
    }
}
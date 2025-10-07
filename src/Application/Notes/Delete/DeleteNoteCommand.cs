using Application.Abstractions.Messaging;

namespace Application.Notes.Delete;

public sealed class DeleteNoteCommand : ICommand
{
    public Guid NoteId { get; set; }
    public Guid UserId { get; set; }
}
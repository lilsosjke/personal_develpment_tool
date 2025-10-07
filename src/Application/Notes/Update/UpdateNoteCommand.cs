using Application.Abstractions.Messaging;

namespace Application.Notes.Update;

public sealed class UpdateNoteCommand : ICommand
{
    public Guid NoteId { get; set; }
    public Guid UserId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public List<string> Tags { get; set; } = [];
}
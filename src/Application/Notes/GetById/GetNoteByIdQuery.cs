using Application.Abstractions.Messaging;
using Application.Notes.Get;

namespace Application.Notes.GetById;

public sealed record GetNoteByIdQuery(Guid NoteId, Guid UserId) : IQuery<NoteResponse>;
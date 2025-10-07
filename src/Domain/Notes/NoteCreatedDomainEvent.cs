using SharedKernel;

namespace Domain.Notes;

public sealed record NoteCreatedDomainEvent(Guid NoteId, Guid UserId) : IDomainEvent;
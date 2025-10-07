using SharedKernel;

namespace Domain.Notes;

public sealed record NoteDeletedDomainEvent(Guid NoteId, Guid UserId) : IDomainEvent;
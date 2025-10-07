using SharedKernel;

namespace Domain.Notes;

public sealed record NoteUpdatedDomainEvent(Guid NoteId, Guid UserId) : IDomainEvent;
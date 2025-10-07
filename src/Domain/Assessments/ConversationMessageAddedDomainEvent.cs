using SharedKernel;

namespace Domain.Assessments;

public sealed record ConversationMessageAddedDomainEvent(
    Guid AssessmentId,
    Guid UserId,
    Guid MessageId,
    MessageType MessageType) : IDomainEvent;
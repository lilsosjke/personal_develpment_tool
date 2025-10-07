using Domain.Assessments;

namespace Application.Abstractions.Repositories;

public interface IConversationMessageRepository
{
    Task<ConversationMessage?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<List<ConversationMessage>> GetByAssessmentIdAsync(Guid assessmentId, CancellationToken cancellationToken = default);
    Task<List<ConversationMessage>> GetUserResponsesByAssessmentIdAsync(Guid assessmentId, CancellationToken cancellationToken = default);
    Task<ConversationMessage?> GetLastMessageByAssessmentIdAsync(Guid assessmentId, CancellationToken cancellationToken = default);
    Task<int> GetMessageCountByAssessmentIdAsync(Guid assessmentId, CancellationToken cancellationToken = default);
    Task AddAsync(ConversationMessage message, CancellationToken cancellationToken = default);
    Task AddRangeAsync(IEnumerable<ConversationMessage> messages, CancellationToken cancellationToken = default);
    void Update(ConversationMessage message);
    void Delete(ConversationMessage message);
}
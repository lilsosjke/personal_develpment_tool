using Application.Abstractions.Repositories;
using Domain.Assessments;
using Infrastructure.Database;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Infrastructure.Repositories;

internal sealed class ConversationMessageRepository(ApplicationDbContext context, ILogger<ConversationMessageRepository> logger)
    : IConversationMessageRepository
{
    public async Task<ConversationMessage?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        try
        {
            return await context.ConversationMessages
                .SingleOrDefaultAsync(m => m.Id == id, cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error retrieving conversation message with ID {MessageId}", id);
            throw;
        }
    }

    public async Task<List<ConversationMessage>> GetByAssessmentIdAsync(Guid assessmentId, CancellationToken cancellationToken = default)
    {
        try
        {
            return await context.ConversationMessages
                .Where(m => m.AssessmentId == assessmentId)
                .OrderBy(m => m.SequenceNumber)
                .ToListAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error retrieving conversation messages for assessment {AssessmentId}", assessmentId);
            throw;
        }
    }

    public async Task<List<ConversationMessage>> GetUserResponsesByAssessmentIdAsync(Guid assessmentId, CancellationToken cancellationToken = default)
    {
        try
        {
            return await context.ConversationMessages
                .Where(m => m.AssessmentId == assessmentId && m.Type == MessageType.UserResponse)
                .OrderBy(m => m.SequenceNumber)
                .ToListAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error retrieving user responses for assessment {AssessmentId}", assessmentId);
            throw;
        }
    }

    public async Task<ConversationMessage?> GetLastMessageByAssessmentIdAsync(Guid assessmentId, CancellationToken cancellationToken = default)
    {
        try
        {
            return await context.ConversationMessages
                .Where(m => m.AssessmentId == assessmentId)
                .OrderByDescending(m => m.SequenceNumber)
                .FirstOrDefaultAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error retrieving last message for assessment {AssessmentId}", assessmentId);
            throw;
        }
    }

    public async Task<int> GetMessageCountByAssessmentIdAsync(Guid assessmentId, CancellationToken cancellationToken = default)
    {
        try
        {
            return await context.ConversationMessages
                .CountAsync(m => m.AssessmentId == assessmentId, cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error counting messages for assessment {AssessmentId}", assessmentId);
            throw;
        }
    }

    public async Task AddAsync(ConversationMessage message, CancellationToken cancellationToken = default)
    {
        try
        {
            await context.ConversationMessages.AddAsync(message, cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error adding conversation message with ID {MessageId}", message.Id);
            throw;
        }
    }

    public async Task AddRangeAsync(IEnumerable<ConversationMessage> messages, CancellationToken cancellationToken = default)
    {
        try
        {
            await context.ConversationMessages.AddRangeAsync(messages, cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error adding multiple conversation messages");
            throw;
        }
    }

    public void Update(ConversationMessage message)
    {
        try
        {
            context.ConversationMessages.Update(message);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error updating conversation message with ID {MessageId}", message.Id);
            throw;
        }
    }

    public void Delete(ConversationMessage message)
    {
        try
        {
            context.ConversationMessages.Remove(message);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error deleting conversation message with ID {MessageId}", message.Id);
            throw;
        }
    }
}
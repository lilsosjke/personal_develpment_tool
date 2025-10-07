using Application.Abstractions.Authentication;
using Application.Abstractions.Chatbot;
using Application.Abstractions.Data;
using Application.Abstractions.Messaging;
using Domain.Assessments;
using Domain.Users;
using Microsoft.EntityFrameworkCore;
using SharedKernel;

namespace Application.Assessments.SendMessage;

internal sealed class SendMessageCommandHandler(
    IApplicationDbContext context,
    IUserContext userContext,
    IChatbotService chatbotService)
    : ICommandHandler<SendMessageCommand, SendMessageResponse>
{
    public async Task<Result<SendMessageResponse>> Handle(SendMessageCommand command, CancellationToken cancellationToken)
    {
        if (userContext.UserId != command.UserId)
        {
            return Result.Failure<SendMessageResponse>(UserErrors.Unauthorized());
        }

        var assessment = await context.WeeklyAssessments
            .Include(a => a.Messages)
            .SingleOrDefaultAsync(a => a.Id == command.AssessmentId, cancellationToken);

        if (assessment is null)
        {
            return Result.Failure<SendMessageResponse>(AssessmentErrors.NotFound(command.AssessmentId));
        }

        if (assessment.UserId != command.UserId)
        {
            return Result.Failure<SendMessageResponse>(UserErrors.Unauthorized());
        }

        if (assessment.Status != AssessmentStatus.InProgress)
        {
            return Result.Failure<SendMessageResponse>(AssessmentErrors.AssessmentNotInProgress(command.AssessmentId));
        }

        // Validate message content
        if (string.IsNullOrWhiteSpace(command.Message))
        {
            return Result.Failure<SendMessageResponse>(ChatbotErrors.MessageContentEmpty);
        }

        if (command.Message.Length > 2000)
        {
            return Result.Failure<SendMessageResponse>(ChatbotErrors.MessageTooLong);
        }

        // Process message through chatbot service
        var chatbotResponse = await chatbotService.ProcessUserMessageAsync(assessment, command.Message, cancellationToken);

        // Assessment remains in InProgress status until manually completed

        await context.SaveChangesAsync(cancellationToken);

        return new SendMessageResponse
        {
            BotResponse = chatbotResponse.BotMessage,
            IsAssessmentComplete = chatbotResponse.IsAssessmentComplete,
            ConversationProgress = chatbotResponse.ConversationProgress,
            SuggestedResponses = chatbotResponse.SuggestedResponses
        };
    }
}
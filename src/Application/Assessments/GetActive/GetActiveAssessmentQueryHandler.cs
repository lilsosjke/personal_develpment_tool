using Application.Abstractions.Authentication;
using Application.Abstractions.Chatbot;
using Application.Abstractions.Data;
using Application.Abstractions.Messaging;
using Domain.Assessments;
using Domain.Users;
using Microsoft.EntityFrameworkCore;
using SharedKernel;

namespace Application.Assessments.GetActive;

internal sealed class GetActiveAssessmentQueryHandler(
    IApplicationDbContext context,
    IUserContext userContext,
    IChatbotService chatbotService)
    : IQueryHandler<GetActiveAssessmentQuery, ActiveAssessmentResponse?>
{
    public async Task<Result<ActiveAssessmentResponse?>> Handle(GetActiveAssessmentQuery query, CancellationToken cancellationToken)
    {
        if (query.UserId != userContext.UserId)
        {
            return Result.Failure<ActiveAssessmentResponse?>(UserErrors.Unauthorized());
        }

        var assessment = await context.WeeklyAssessments
            .Include(a => a.Messages)
            .Where(a => a.UserId == query.UserId && a.Status == AssessmentStatus.InProgress)
            .OrderByDescending(a => a.CreatedAt)
            .FirstOrDefaultAsync(cancellationToken);

        if (assessment is null)
        {
            return Result.Success<ActiveAssessmentResponse?>(null);
        }

        var messageCount = assessment.Messages.Count;
        var conversationProgress = CalculateConversationProgress(assessment.Messages);

        // Get last bot message
        var lastBotMessage = assessment.Messages
            .Where(m => m.Type == MessageType.BotQuestion || m.Type == MessageType.BotAcknowledgment)
            .OrderByDescending(m => m.SequenceNumber)
            .FirstOrDefault()?.Content;

        // Get suggested responses for current category
        var suggestedResponses = new List<string>();
        if (assessment.Status == AssessmentStatus.InProgress)
        {
            var currentCategory = GetCurrentQuestionCategory(assessment.Messages);
            suggestedResponses = GetSuggestedResponses(currentCategory);
        }

        var response = new ActiveAssessmentResponse
        {
            Id = assessment.Id,
            UserId = assessment.UserId,
            WeekStartDate = assessment.WeekStartDate,
            Status = assessment.Status,
            CreatedAt = assessment.CreatedAt,
            CompletedAt = assessment.CompletedAt,
            MessageCount = messageCount,
            ConversationProgress = conversationProgress,
            LastBotMessage = lastBotMessage,
            SuggestedResponses = suggestedResponses
        };

        return Result.Success<ActiveAssessmentResponse?>(response);
    }

    private static int CalculateConversationProgress(List<ConversationMessage> messages)
    {
        var assessmentCategories = new[] { "achievements", "mood", "challenges", "future" };

        var userResponses = messages.Where(m => m.Type == MessageType.UserResponse).ToList();
        var categoriesWithResponses = userResponses
            .Select(m => m.QuestionCategory)
            .Where(c => !string.IsNullOrEmpty(c))
            .Distinct()
            .Count();

        return (int)((double)categoriesWithResponses / assessmentCategories.Length * 100);
    }

    private static string GetCurrentQuestionCategory(List<ConversationMessage> messages)
    {
        var lastBotQuestion = messages
            .Where(m => m.Type == MessageType.BotQuestion)
            .OrderByDescending(m => m.SequenceNumber)
            .FirstOrDefault();

        return lastBotQuestion?.QuestionCategory ?? "achievements";
    }

    private static List<string> GetSuggestedResponses(string category)
    {
        return category switch
        {
            "achievements" =>
            [
                "I completed my daily exercise routine",
                "I finished an important project at work",
                "I learned something new",
                "I spent quality time with family"
            ],
            "mood" =>
            [
                "I felt energetic and positive most days",
                "I had some ups and downs but overall okay",
                "I felt stressed but managed to cope",
                "I felt calm and balanced"
            ],
            "challenges" =>
            [
                "I struggled with time management",
                "I had trouble staying motivated",
                "I faced some health issues",
                "I had difficulty with my routine"
            ],
            "future" =>
            [
                "I want to be more consistent with my habits",
                "I'd like to improve my work-life balance",
                "I want to focus on my health and wellness",
                "I'd like to learn something new"
            ],
            _ => []
        };
    }
}
using Application.Abstractions.AI;
using Application.Abstractions.Authentication;
using Application.Abstractions.Chatbot;
using Application.Abstractions.Data;
using Application.Abstractions.Messaging;
using Domain.Assessments;
using Domain.Users;
using Microsoft.EntityFrameworkCore;
using SharedKernel;

namespace Application.Assessments.Complete;

internal sealed class CompleteAssessmentCommandHandler(
    IApplicationDbContext context,
    IUserContext userContext,
    IAIAnalysisService aiAnalysisService,
    IChatbotService chatbotService)
    : ICommandHandler<CompleteAssessmentCommand, CompleteAssessmentResponse>
{
    public async Task<Result<CompleteAssessmentResponse>> Handle(CompleteAssessmentCommand command, CancellationToken cancellationToken)
    {
        if (userContext.UserId != command.UserId)
        {
            return Result.Failure<CompleteAssessmentResponse>(UserErrors.Unauthorized());
        }

        var assessment = await context.WeeklyAssessments
            .Include(a => a.Messages)
            .SingleOrDefaultAsync(a => a.Id == command.AssessmentId, cancellationToken);

        if (assessment is null)
        {
            return Result.Failure<CompleteAssessmentResponse>(AssessmentErrors.NotFound(command.AssessmentId));
        }

        if (assessment.UserId != command.UserId)
        {
            return Result.Failure<CompleteAssessmentResponse>(UserErrors.Unauthorized());
        }

        if (assessment.Status != AssessmentStatus.InProgress)
        {
            return Result.Failure<CompleteAssessmentResponse>(AssessmentErrors.InvalidStatus(assessment.Status, AssessmentStatus.InProgress));
        }

        // Check if conversation is complete
        var isComplete = await chatbotService.IsAssessmentCompleteAsync(assessment.Messages, cancellationToken);
        if (!isComplete)
        {
            return Result.Failure<CompleteAssessmentResponse>(AssessmentErrors.ConversationNotComplete());
        }

        // Perform AI analysis
        var analysisResult = await aiAnalysisService.AnalyzeResponsesAsync(assessment.Messages, cancellationToken);

        // Create analysis with correct assessment ID
        var analysis = AssessmentAnalysis.Create(
            assessment.Id,
            analysisResult.MoodScore,
            analysisResult.ConfidenceLevel,
            analysisResult.ExtractedThemes,
            analysisResult.Challenges,
            analysisResult.Achievements,
            analysisResult.Sentiment);

        // Generate advice
        var advice = await aiAnalysisService.GenerateAdviceAsync(analysis, assessment.Id, cancellationToken);

        // Complete assessment with analysis and advice
        assessment.CompleteAssessment(analysis, advice);

        // Add entities to context
        context.AssessmentAnalyses.Add(analysis);
        context.GeneratedAdvice.AddRange(advice);

        await context.SaveChangesAsync(cancellationToken);

        // Generate completion message
        var completionMessage = await chatbotService.GetCompletionMessageAsync(analysis, cancellationToken);

        return new CompleteAssessmentResponse
        {
            CompletionMessage = completionMessage,
            MoodScore = analysis.MoodScore,
            ExtractedThemes = analysis.ExtractedThemes,
            GeneratedAdvice = advice.Select(a => a.Title).ToList()
        };
    }
}
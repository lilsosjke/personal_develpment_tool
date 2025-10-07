using Application.Abstractions.Authentication;
using Application.Abstractions.Chatbot;
using Application.Abstractions.Data;
using Application.Abstractions.Messaging;
using Domain.Assessments;
using Domain.Users;
using Microsoft.EntityFrameworkCore;
using SharedKernel;

namespace Application.Assessments.Start;

internal sealed class StartAssessmentCommandHandler(
    IApplicationDbContext context,
    IUserContext userContext,
    IChatbotService chatbotService)
    : ICommandHandler<StartAssessmentCommand, StartAssessmentResponse>
{
    public async Task<Result<StartAssessmentResponse>> Handle(StartAssessmentCommand command, CancellationToken cancellationToken)
    {
        if (userContext.UserId != command.UserId)
        {
            return Result.Failure<StartAssessmentResponse>(UserErrors.Unauthorized());
        }

        User? user = await context.Users.AsNoTracking()
            .SingleOrDefaultAsync(u => u.Id == command.UserId, cancellationToken);

        if (user is null)
        {
            return Result.Failure<StartAssessmentResponse>(UserErrors.NotFound(command.UserId));
        }

        // Check if assessment already exists for this week
        var existingAssessment = await context.WeeklyAssessments
            .AsNoTracking()
            .SingleOrDefaultAsync(a => a.UserId == command.UserId && a.WeekStartDate == command.WeekStartDate, cancellationToken);

        if (existingAssessment is not null)
        {
            return Result.Failure<StartAssessmentResponse>(AssessmentErrors.AlreadyExists(command.UserId, command.WeekStartDate));
        }

        var assessment = WeeklyAssessment.Create(
            command.UserId,
            command.WeekStartDate);

        assessment.StartAssessment();

        context.WeeklyAssessments.Add(assessment);

        await context.SaveChangesAsync(cancellationToken);

        // Get greeting and first question from chatbot service
        var greetingMessage = await chatbotService.GetGreetingMessageAsync(cancellationToken);
        var firstQuestion = await chatbotService.GetNextQuestionAsync("achievements", [], cancellationToken);

        var response = new StartAssessmentResponse
        {
            AssessmentId = assessment.Id,
            GreetingMessage = greetingMessage,
            FirstQuestion = firstQuestion,
            SuggestedResponses = GetSuggestedResponses("achievements"),
            WeekStartDate = command.WeekStartDate,
            WeekEndDate = command.WeekStartDate.AddDays(6)
        };

        return Result.Success(response);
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
            _ => []
        };
    }
}
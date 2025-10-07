using Application.Abstractions.Messaging;
using Application.Assessments.GetScoreboard;
using SharedKernel;
using Web.Api.Extensions;
using Web.Api.Infrastructure;

namespace Web.Api.Endpoints.Assessments;

internal sealed class GetTrends : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("assessments/trends", async (
            Guid userId,
            int weeksBack,
            IQueryHandler<GetScoreboardQuery, ScoreboardResponse> handler,
            CancellationToken cancellationToken) =>
        {
            var query = new GetScoreboardQuery(userId, weeksBack);

            Result<ScoreboardResponse> result = await handler.Handle(query, cancellationToken);

            return result.Match(
                response => Results.Ok(new
                {
                    MoodTrend = response.MoodTrend,
                    WeeklyMoodData = response.WeeklyMoodData,
                    ThemeFrequencies = response.ThemeFrequencies,
                    AverageMoodScore = response.AverageMoodScore
                }),
                CustomResults.Problem);
        })
        .WithTags(Tags.Assessments)
        .RequireAuthorization()
        .WithSummary("Get assessment trends")
        .WithDescription("Retrieves trend data for progress visualization");
    }
}
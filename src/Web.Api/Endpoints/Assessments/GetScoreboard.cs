using Application.Abstractions.Messaging;
using Application.Assessments.GetScoreboard;
using SharedKernel;
using Web.Api.Extensions;
using Web.Api.Infrastructure;

namespace Web.Api.Endpoints.Assessments;

internal sealed class GetScoreboard : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("assessments/scoreboard", async (
            Guid userId,
            int weeksBack,
            IQueryHandler<GetScoreboardQuery, ScoreboardResponse> handler,
            CancellationToken cancellationToken) =>
        {
            var query = new GetScoreboardQuery(userId, weeksBack);

            Result<ScoreboardResponse> result = await handler.Handle(query, cancellationToken);

            return result.Match(Results.Ok, CustomResults.Problem);
        })
        .WithTags(Tags.Assessments)
        .RequireAuthorization()
        .WithSummary("Get user scoreboard")
        .WithDescription("Retrieves comprehensive metrics and trends for the user's assessments");
    }
}
using Application.Abstractions.Messaging;
using Application.Assessments.GetActive;
using SharedKernel;
using Web.Api.Extensions;
using Web.Api.Infrastructure;

namespace Web.Api.Endpoints.Assessments;

internal sealed class GetActive : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("assessments/active", async (
            Guid userId,
            IQueryHandler<GetActiveAssessmentQuery, ActiveAssessmentResponse?> handler,
            CancellationToken cancellationToken) =>
        {
            var query = new GetActiveAssessmentQuery(userId);

            Result<ActiveAssessmentResponse?> result = await handler.Handle(query, cancellationToken);

            return result.Match(Results.Ok, CustomResults.Problem);
        })
        .WithTags(Tags.Assessments)
        .RequireAuthorization()
        .WithSummary("Get active assessment")
        .WithDescription("Retrieves the current active assessment for the user, if any");
    }
}
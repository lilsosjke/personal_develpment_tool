using Application.Abstractions.Messaging;
using Application.Assessments.GetActive;
using SharedKernel;
using Web.Api.Extensions;
using Web.Api.Infrastructure;

namespace Web.Api.Endpoints.Assessments;

internal sealed class Get : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("assessments/{assessmentId:guid}", async (
            Guid assessmentId,
            Guid userId,
            IQueryHandler<GetActiveAssessmentQuery, ActiveAssessmentResponse?> handler,
            CancellationToken cancellationToken) =>
        {
            var query = new GetActiveAssessmentQuery(userId);

            Result<ActiveAssessmentResponse?> result = await handler.Handle(query, cancellationToken);

            return result.Match(
                response => response != null && response.Id == assessmentId
                    ? Results.Ok(response)
                    : Results.NotFound(),
                CustomResults.Problem);
        })
        .WithTags(Tags.Assessments)
        .RequireAuthorization()
        .WithSummary("Get assessment details")
        .WithDescription("Retrieves details for a specific assessment");
    }
}
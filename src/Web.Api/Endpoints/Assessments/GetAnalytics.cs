using Application.Abstractions.Services;
using SharedKernel;
using Web.Api.Extensions;
using Web.Api.Infrastructure;

namespace Web.Api.Endpoints.Assessments;

internal sealed class GetAnalytics : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("assessments/analytics", async (
            Guid userId,
            DateTime? fromDate,
            IAssessmentIntegrationService integrationService,
            CancellationToken cancellationToken) =>
        {
            try
            {
                var analytics = await integrationService.GetAnalyticsDataAsync(userId, fromDate, cancellationToken);
                return Results.Ok(analytics);
            }
            catch (Exception ex)
            {
                return CustomResults.Problem(Error.Problem("Analytics.Error", ex.Message));
            }
        })
        .WithTags(Tags.Assessments)
        .RequireAuthorization()
        .WithSummary("Get assessment analytics")
        .WithDescription("Retrieves comprehensive analytics data for assessments and mood tracking");
    }
}
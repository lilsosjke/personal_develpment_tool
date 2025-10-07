using Application.Abstractions.Services;
using SharedKernel;
using Web.Api.Extensions;
using Web.Api.Infrastructure;

namespace Web.Api.Endpoints.Assessments;

internal sealed class GetHabitCorrelation : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("assessments/habit-correlation", async (
            Guid userId,
            int weeksBack,
            IAssessmentIntegrationService integrationService,
            CancellationToken cancellationToken) =>
        {
            try
            {
                var correlation = await integrationService.GetHabitMoodCorrelationAsync(userId, weeksBack, cancellationToken);
                return Results.Ok(correlation);
            }
            catch (Exception ex)
            {
                return CustomResults.Problem(Error.Problem("Correlation.Error", ex.Message));
            }
        })
        .WithTags(Tags.Assessments)
        .RequireAuthorization()
        .WithSummary("Get habit-mood correlation")
        .WithDescription("Analyzes the correlation between habit completion rates and mood scores");
    }
}
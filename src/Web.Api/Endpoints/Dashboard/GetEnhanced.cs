using Application.Abstractions.Messaging;
using Application.Abstractions.Services;
using Application.Habits.GetDashboard;
using SharedKernel;
using Web.Api.Extensions;
using Web.Api.Infrastructure;

namespace Web.Api.Endpoints.Dashboard;

internal sealed class GetEnhanced : IEndpoint
{
    public sealed class EnhancedDashboardResponse
    {
        public DashboardResponse HabitsAndNotes { get; set; } = new();
        public object AssessmentData { get; set; } = new();
        public List<object> Widgets { get; set; } = [];
        public List<object> PersonalInsights { get; set; } = [];
    }

    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("dashboard/enhanced", async (
            Guid userId,
            IQueryHandler<GetDashboardQuery, DashboardResponse> dashboardHandler,
            IAssessmentIntegrationService integrationService,
            CancellationToken cancellationToken) =>
        {
            try
            {
                // Get existing dashboard data
                var dashboardQuery = new GetDashboardQuery(userId);
                var dashboardResult = await dashboardHandler.Handle(dashboardQuery, cancellationToken);

                if (dashboardResult.IsFailure)
                {
                    return CustomResults.Problem(dashboardResult.Error);
                }

                // Get assessment integration data
                var assessmentData = await integrationService.GetDashboardDataAsync(userId, cancellationToken);
                var widgets = await integrationService.GetDashboardWidgetsAsync(userId, cancellationToken);
                var insights = await integrationService.GetPersonalInsightsAsync(userId, cancellationToken);

                var enhancedResponse = new EnhancedDashboardResponse
                {
                    HabitsAndNotes = dashboardResult.Value,
                    AssessmentData = assessmentData,
                    Widgets = widgets.Cast<object>().ToList(),
                    PersonalInsights = insights.Cast<object>().ToList()
                };

                return Results.Ok(enhancedResponse);
            }
            catch (Exception ex)
            {
                return CustomResults.Problem(Error.Problem("Dashboard.Enhanced.Error", ex.Message));
            }
        })
        .WithTags(Tags.Dashboard)
        .RequireAuthorization()
        .WithSummary("Get enhanced dashboard with assessment integration")
        .WithDescription("Retrieves dashboard data enhanced with assessment insights, widgets, and personal analytics");
    }
}
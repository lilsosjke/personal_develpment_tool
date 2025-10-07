using Application.Abstractions.Messaging;
using Application.Assessments.GetActiveAdvice;
using Domain.Assessments;
using SharedKernel;
using Web.Api.Extensions;
using Web.Api.Infrastructure;

namespace Web.Api.Endpoints.Assessments;

internal sealed class GetActiveAdvice : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("advice/active", async (
            Guid userId,
            AdviceCategory? category,
            bool includeOverdue,
            IQueryHandler<GetActiveAdviceQuery, List<ActiveAdviceResponse>> handler,
            CancellationToken cancellationToken) =>
        {
            var query = new GetActiveAdviceQuery(userId, category, includeOverdue);

            Result<List<ActiveAdviceResponse>> result = await handler.Handle(query, cancellationToken);

            return result.Match(Results.Ok, CustomResults.Problem);
        })
        .WithTags(Tags.Assessments)
        .RequireAuthorization()
        .WithSummary("Get active advice")
        .WithDescription("Retrieves current active advice items with optional filtering by category");
    }
}
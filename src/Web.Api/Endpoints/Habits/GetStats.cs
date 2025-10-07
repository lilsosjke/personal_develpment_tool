using Application.Abstractions.Messaging;
using Application.Habits.GetStats;
using SharedKernel;
using Web.Api.Extensions;
using Web.Api.Infrastructure;

namespace Web.Api.Endpoints.Habits;

internal sealed class GetStats : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("habits/{id:guid}/stats", async (
            Guid id,
            Guid userId,
            IQueryHandler<GetHabitStatsQuery, HabitStatsResponse> handler,
            CancellationToken cancellationToken) =>
        {
            var query = new GetHabitStatsQuery(id, userId);

            Result<HabitStatsResponse> result = await handler.Handle(query, cancellationToken);

            return result.Match(Results.Ok, CustomResults.Problem);
        })
        .WithTags(Tags.Habits)
        .RequireAuthorization();
    }
}
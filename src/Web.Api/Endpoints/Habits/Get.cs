using Application.Abstractions.Messaging;
using Application.Habits.Get;
using SharedKernel;
using Web.Api.Extensions;
using Web.Api.Infrastructure;

namespace Web.Api.Endpoints.Habits;

internal sealed class Get : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("habits", async (
            Guid userId,
            bool activeOnly,
            IQueryHandler<GetHabitsQuery, List<HabitResponse>> handler,
            CancellationToken cancellationToken) =>
        {
            var query = new GetHabitsQuery(userId, activeOnly);

            Result<List<HabitResponse>> result = await handler.Handle(query, cancellationToken);

            return result.Match(Results.Ok, CustomResults.Problem);
        })
        .WithTags(Tags.Habits)
        .RequireAuthorization();
    }
}
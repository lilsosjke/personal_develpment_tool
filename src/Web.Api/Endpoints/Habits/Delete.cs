using Application.Abstractions.Messaging;
using Application.Habits.Delete;
using SharedKernel;
using Web.Api.Extensions;
using Web.Api.Infrastructure;

namespace Web.Api.Endpoints.Habits;

internal sealed class Delete : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapDelete("habits/{id:guid}", async (
            Guid id,
            Guid userId,
            ICommandHandler<DeleteHabitCommand> handler,
            CancellationToken cancellationToken) =>
        {
            var command = new DeleteHabitCommand
            {
                HabitId = id,
                UserId = userId
            };

            Result result = await handler.Handle(command, cancellationToken);

            return result.Match(() => Results.NoContent(), CustomResults.Problem);
        })
        .WithTags(Tags.Habits)
        .RequireAuthorization();
    }
}
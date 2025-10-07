using Application.Abstractions.Messaging;
using Application.Habits.Complete;
using SharedKernel;
using Web.Api.Extensions;
using Web.Api.Infrastructure;

namespace Web.Api.Endpoints.Habits;

internal sealed class Complete : IEndpoint
{
    public sealed class Request
    {
        public Guid UserId { get; set; }
        public string? Notes { get; set; }
    }

    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost("habits/{id:guid}/complete", async (
            Guid id,
            Request request,
            ICommandHandler<CompleteHabitCommand, Guid> handler,
            CancellationToken cancellationToken) =>
        {
            var command = new CompleteHabitCommand
            {
                HabitId = id,
                UserId = request.UserId,
                Notes = request.Notes
            };

            Result<Guid> result = await handler.Handle(command, cancellationToken);

            return result.Match(Results.Ok, CustomResults.Problem);
        })
        .WithTags(Tags.Habits)
        .RequireAuthorization();
    }
}
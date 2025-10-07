using Application.Abstractions.Messaging;
using Application.Habits.Update;
using Domain.Habits;
using SharedKernel;
using Web.Api.Extensions;
using Web.Api.Infrastructure;

namespace Web.Api.Endpoints.Habits;

internal sealed class Update : IEndpoint
{
    public sealed class Request
    {
        public Guid UserId { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public HabitFrequency Frequency { get; set; }
    }

    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPut("habits/{id:guid}", async (
            Guid id,
            Request request,
            ICommandHandler<UpdateHabitCommand> handler,
            CancellationToken cancellationToken) =>
        {
            var command = new UpdateHabitCommand
            {
                HabitId = id,
                UserId = request.UserId,
                Name = request.Name,
                Description = request.Description,
                Frequency = request.Frequency
            };

            Result result = await handler.Handle(command, cancellationToken);

            return result.Match(() => Results.NoContent(), CustomResults.Problem);
        })
        .WithTags(Tags.Habits)
        .RequireAuthorization();
    }
}
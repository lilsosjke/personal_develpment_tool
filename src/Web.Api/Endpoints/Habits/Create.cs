using Application.Abstractions.Messaging;
using Application.Habits.Create;
using Domain.Habits;
using SharedKernel;
using Web.Api.Extensions;
using Web.Api.Infrastructure;

namespace Web.Api.Endpoints.Habits;

internal sealed class Create : IEndpoint
{
    public sealed class Request
    {
        public Guid UserId { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public HabitFrequency Frequency { get; set; }
        public DateTime? StartDate { get; set; }
    }

    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost("habits", async (
            Request request,
            ICommandHandler<CreateHabitCommand, Guid> handler,
            CancellationToken cancellationToken) =>
        {
            var command = new CreateHabitCommand
            {
                UserId = request.UserId,
                Name = request.Name,
                Description = request.Description,
                Frequency = request.Frequency,
                StartDate = request.StartDate
            };

            Result<Guid> result = await handler.Handle(command, cancellationToken);

            return result.Match(Results.Ok, CustomResults.Problem);
        })
        .WithTags(Tags.Habits)
        .RequireAuthorization();
    }
}
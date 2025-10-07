using Application.Abstractions.Messaging;
using Application.Assessments.UpdateAdviceStatus;
using Domain.Assessments;
using SharedKernel;
using Web.Api.Extensions;
using Web.Api.Infrastructure;

namespace Web.Api.Endpoints.Assessments;

internal sealed class UpdateAdviceStatus : IEndpoint
{
    public sealed class Request
    {
        public AdviceStatus Status { get; set; }
        public string? CompletionNotes { get; set; }
    }

    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPut("advice/{adviceId:guid}/status", async (
            Guid adviceId,
            Guid userId,
            Request request,
            ICommandHandler<UpdateAdviceStatusCommand> handler,
            CancellationToken cancellationToken) =>
        {
            var command = new UpdateAdviceStatusCommand
            {
                AdviceId = adviceId,
                UserId = userId,
                Status = request.Status,
                CompletionNotes = request.CompletionNotes
            };

            Result result = await handler.Handle(command, cancellationToken);

            return result.Match(() => Results.NoContent(), CustomResults.Problem);
        })
        .WithTags(Tags.Assessments)
        .RequireAuthorization()
        .WithSummary("Update advice status")
        .WithDescription("Updates the status of an advice item (e.g., mark as completed or dismissed)");
    }
}
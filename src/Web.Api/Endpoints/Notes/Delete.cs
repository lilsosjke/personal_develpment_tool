using Application.Abstractions.Messaging;
using Application.Notes.Delete;
using SharedKernel;
using Web.Api.Extensions;
using Web.Api.Infrastructure;

namespace Web.Api.Endpoints.Notes;

internal sealed class Delete : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapDelete("notes/{id:guid}", async (
            Guid id,
            Guid userId,
            ICommandHandler<DeleteNoteCommand> handler,
            CancellationToken cancellationToken) =>
        {
            var command = new DeleteNoteCommand
            {
                NoteId = id,
                UserId = userId
            };

            Result result = await handler.Handle(command, cancellationToken);

            return result.Match(() => Results.NoContent(), CustomResults.Problem);
        })
        .WithTags(Tags.Notes)
        .RequireAuthorization();
    }
}
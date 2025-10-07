using Application.Abstractions.Messaging;
using Application.Notes.Update;
using SharedKernel;
using Web.Api.Extensions;
using Web.Api.Infrastructure;

namespace Web.Api.Endpoints.Notes;

internal sealed class Update : IEndpoint
{
    public sealed class Request
    {
        public Guid UserId { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Content { get; set; } = string.Empty;
        public string Category { get; set; } = string.Empty;
        public List<string> Tags { get; set; } = [];
    }

    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPut("notes/{id:guid}", async (
            Guid id,
            Request request,
            ICommandHandler<UpdateNoteCommand> handler,
            CancellationToken cancellationToken) =>
        {
            var command = new UpdateNoteCommand
            {
                NoteId = id,
                UserId = request.UserId,
                Title = request.Title,
                Content = request.Content,
                Category = request.Category,
                Tags = request.Tags
            };

            Result result = await handler.Handle(command, cancellationToken);

            return result.Match(() => Results.NoContent(), CustomResults.Problem);
        })
        .WithTags(Tags.Notes)
        .RequireAuthorization();
    }
}
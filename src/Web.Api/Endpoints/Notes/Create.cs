using Application.Abstractions.Messaging;
using Application.Notes.Create;
using SharedKernel;
using Web.Api.Extensions;
using Web.Api.Infrastructure;

namespace Web.Api.Endpoints.Notes;

internal sealed class Create : IEndpoint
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
        app.MapPost("notes", async (
            Request request,
            ICommandHandler<CreateNoteCommand, Guid> handler,
            CancellationToken cancellationToken) =>
        {
            var command = new CreateNoteCommand
            {
                UserId = request.UserId,
                Title = request.Title,
                Content = request.Content,
                Category = request.Category,
                Tags = request.Tags
            };

            Result<Guid> result = await handler.Handle(command, cancellationToken);

            return result.Match(Results.Ok, CustomResults.Problem);
        })
        .WithTags(Tags.Notes)
        .RequireAuthorization();
    }
}
using Application.Abstractions.Messaging;
using Application.Notes.Get;
using SharedKernel;
using Web.Api.Extensions;
using Web.Api.Infrastructure;

namespace Web.Api.Endpoints.Notes;

internal sealed class Get : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("notes", async (
            Guid userId,
            int page,
            int pageSize,
            string? category,
            IQueryHandler<GetNotesQuery, GetNotesResponse> handler,
            CancellationToken cancellationToken) =>
        {
            var query = new GetNotesQuery(userId, page, pageSize, category);

            Result<GetNotesResponse> result = await handler.Handle(query, cancellationToken);

            return result.Match(Results.Ok, CustomResults.Problem);
        })
        .WithTags(Tags.Notes)
        .RequireAuthorization();
    }
}
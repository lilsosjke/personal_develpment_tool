using Application.Abstractions.Messaging;
using Application.Notes.Get;
using Application.Notes.Search;
using SharedKernel;
using Web.Api.Extensions;
using Web.Api.Infrastructure;

namespace Web.Api.Endpoints.Notes;

internal sealed class Search : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("notes/search", async (
            Guid userId,
            string searchTerm,
            int page,
            int pageSize,
            string? category,
            IQueryHandler<SearchNotesQuery, GetNotesResponse> handler,
            CancellationToken cancellationToken) =>
        {
            var query = new SearchNotesQuery(userId, searchTerm, page, pageSize, category);

            Result<GetNotesResponse> result = await handler.Handle(query, cancellationToken);

            return result.Match(Results.Ok, CustomResults.Problem);
        })
        .WithTags(Tags.Notes)
        .RequireAuthorization();
    }
}
using Application.Abstractions.Messaging;
using Application.Notes.Get;

namespace Application.Notes.Search;

public sealed record SearchNotesQuery(
    Guid UserId,
    string SearchTerm,
    int Page = 1,
    int PageSize = 10,
    string? Category = null) : IQuery<GetNotesResponse>;
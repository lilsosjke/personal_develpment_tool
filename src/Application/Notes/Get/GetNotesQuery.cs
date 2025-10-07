using Application.Abstractions.Messaging;

namespace Application.Notes.Get;

public sealed record GetNotesQuery(
    Guid UserId,
    int Page = 1,
    int PageSize = 10,
    string? Category = null) : IQuery<GetNotesResponse>;
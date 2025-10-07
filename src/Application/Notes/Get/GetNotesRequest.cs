using Application.Common;

namespace Application.Notes.Get;

public sealed class GetNotesRequest : PaginationRequest
{
    public string? Category { get; set; }
}
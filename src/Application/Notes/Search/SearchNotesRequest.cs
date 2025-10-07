using System.ComponentModel.DataAnnotations;
using Application.Common;

namespace Application.Notes.Search;

public sealed class SearchNotesRequest : PaginationRequest
{
    [Required]
    [MinLength(2, ErrorMessage = "Search term must be at least 2 characters long")]
    public string SearchTerm { get; set; } = string.Empty;

    public string? Category { get; set; }
}
using System.ComponentModel.DataAnnotations;

namespace Application.Notes.Create;

public sealed class CreateNoteRequest
{
    [Required]
    [StringLength(200, MinimumLength = 1)]
    public string Title { get; set; } = string.Empty;

    [Required]
    [MinLength(1)]
    public string Content { get; set; } = string.Empty;

    [Required]
    public string Category { get; set; } = string.Empty;

    public List<string> Tags { get; set; } = [];
}
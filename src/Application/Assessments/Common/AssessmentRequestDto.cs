using System.ComponentModel.DataAnnotations;

namespace Application.Assessments.Common;

public sealed class StartAssessmentRequestDto
{
    [Required]
    public DateTime WeekStartDate { get; set; }
}

public sealed class SendMessageRequestDto
{
    [Required]
    [StringLength(2000, MinimumLength = 1, ErrorMessage = "Message must be between 1 and 2000 characters")]
    public string Message { get; set; } = string.Empty;
}

public sealed class UpdateAdviceStatusRequestDto
{
    [Required]
    public string Status { get; set; } = string.Empty;

    [StringLength(500, ErrorMessage = "Completion notes cannot exceed 500 characters")]
    public string? CompletionNotes { get; set; }
}
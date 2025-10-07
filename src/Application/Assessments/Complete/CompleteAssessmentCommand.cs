using Application.Abstractions.Messaging;

namespace Application.Assessments.Complete;

public sealed class CompleteAssessmentCommand : ICommand<CompleteAssessmentResponse>
{
    public Guid AssessmentId { get; set; }
    public Guid UserId { get; set; }
}

public sealed class CompleteAssessmentResponse
{
    public string CompletionMessage { get; set; } = string.Empty;
    public double MoodScore { get; set; }
    public List<string> ExtractedThemes { get; set; } = [];
    public List<string> GeneratedAdvice { get; set; } = [];
}
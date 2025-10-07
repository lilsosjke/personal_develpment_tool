namespace Application.Assessments.Start;

public sealed class StartAssessmentResponse
{
    public Guid AssessmentId { get; set; }
    public string GreetingMessage { get; set; } = string.Empty;
    public string FirstQuestion { get; set; } = string.Empty;
    public List<string> SuggestedResponses { get; set; } = [];
    public DateTime WeekStartDate { get; set; }
    public DateTime WeekEndDate { get; set; }
}
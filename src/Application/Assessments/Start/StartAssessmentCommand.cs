using Application.Abstractions.Messaging;

namespace Application.Assessments.Start;

public sealed class StartAssessmentCommand : ICommand<StartAssessmentResponse>
{
    public Guid UserId { get; set; }
    public DateTime WeekStartDate { get; set; }
}
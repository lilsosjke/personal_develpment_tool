using Application.Abstractions.Messaging;
using Domain.Goals;

namespace Application.Goals.Create;

public sealed class CreateGoalCommand : ICommand<Guid>
{
    public Guid UserId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public GoalCategory Category { get; set; }
    public GoalFrequency Frequency { get; set; }
    public DateTime StartDate { get; set; }
}

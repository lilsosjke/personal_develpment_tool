using Application.Abstractions.Messaging;
using Domain.Goals;

namespace Application.Goals.Update;

public sealed class UpdateGoalCommand : ICommand
{
    public Guid GoalId { get; set; }
    public Guid UserId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public GoalCategory Category { get; set; }
    public GoalFrequency Frequency { get; set; }
}

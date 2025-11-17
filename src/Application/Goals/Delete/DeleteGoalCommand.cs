using Application.Abstractions.Messaging;

namespace Application.Goals.Delete;

public sealed class DeleteGoalCommand : ICommand
{
    public Guid GoalId { get; set; }
    public Guid UserId { get; set; }
}

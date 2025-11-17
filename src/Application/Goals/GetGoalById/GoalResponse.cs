using Domain.Goals;

namespace Application.Goals.GetGoalById;

public sealed class GoalResponse
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public string Title { get; set; }
    public string Description { get; set; }
    public GoalCategory Category { get; set; }
    public GoalFrequency Frequency { get; set; }
    public DateTime StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public bool IsActive { get; set; }
    public int TotalLogs { get; set; }
    public int CompletedLogs { get; set; }
}

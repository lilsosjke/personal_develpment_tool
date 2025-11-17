namespace Application.Progress.GetProgressHistory;

public sealed class ProgressLogResponse
{
    public Guid Id { get; set; }
    public Guid GoalId { get; set; }
    public DateTime LogDate { get; set; }
    public string ProgressValue { get; set; }
    public string? Notes { get; set; }
}

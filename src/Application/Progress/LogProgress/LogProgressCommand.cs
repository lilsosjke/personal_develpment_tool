using Application.Abstractions.Messaging;

namespace Application.Progress.LogProgress;

public sealed class LogProgressCommand : ICommand<Guid>
{
    public Guid GoalId { get; set; }
    public Guid UserId { get; set; }
    public DateTime LogDate { get; set; }
    public bool? IsCompleted { get; set; }
    public int? PercentageCompleted { get; set; }
    public string? Notes { get; set; }
}

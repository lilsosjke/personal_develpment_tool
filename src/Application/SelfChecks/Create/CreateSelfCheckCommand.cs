using Application.Abstractions.Messaging;
using Domain.SelfChecks;

namespace Application.SelfChecks.Create;

public sealed class CreateSelfCheckCommand : ICommand<Guid>
{
    public Guid UserId { get; set; }
    public DateTime CheckDate { get; set; }
    public MoodLevel Mood { get; set; }
    public MotivationLevel Motivation { get; set; }
    public EnergyLevel Energy { get; set; }
    public string? Notes { get; set; }
}

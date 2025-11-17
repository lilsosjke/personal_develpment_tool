using Domain.SelfChecks;

namespace Application.SelfChecks.GetSelfCheckHistory;

public sealed class SelfCheckResponse
{
    public Guid Id { get; set; }
    public DateTime CheckDate { get; set; }
    public MoodLevel Mood { get; set; }
    public MotivationLevel Motivation { get; set; }
    public EnergyLevel Energy { get; set; }
    public string? Notes { get; set; }
}

namespace Domain.Assessments;

public sealed class IdentifiedChallenge
{
    public string Description { get; set; }
    public ChallengeCategory Category { get; set; }
    public double Severity { get; set; } // 0-1 scale

    public IdentifiedChallenge(string description, ChallengeCategory category, double severity)
    {
        Description = description;
        Category = category;
        Severity = Math.Max(0, Math.Min(1, severity)); // Clamp to 0-1
    }

    public bool IsHighSeverity() => Severity >= 0.7;
    public bool IsModerateSeverity() => Severity >= 0.4 && Severity < 0.7;
    public bool IsLowSeverity() => Severity < 0.4;
}
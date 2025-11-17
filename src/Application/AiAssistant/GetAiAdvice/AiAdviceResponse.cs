namespace Application.AiAssistant.GetAiAdvice;

public sealed class AiAdviceResponse
{
    public string Advice { get; set; }
    public DateTime GeneratedAt { get; set; }
    public List<string> KeyInsights { get; set; } = new();
}

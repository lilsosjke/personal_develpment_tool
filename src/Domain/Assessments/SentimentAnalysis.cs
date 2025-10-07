namespace Domain.Assessments;

public sealed class SentimentAnalysis
{
    public double Positive { get; set; }
    public double Neutral { get; set; }
    public double Negative { get; set; }
    public string OverallSentiment { get; set; } = string.Empty;

    public SentimentAnalysis() { }

    public SentimentAnalysis(double positive, double neutral, double negative)
    {
        // Normalize to ensure they sum to 1
        double total = positive + neutral + negative;
        if (total > 0)
        {
            Positive = positive / total;
            Neutral = neutral / total;
            Negative = negative / total;
        }

        OverallSentiment = GetOverallSentiment();
    }

    private string GetOverallSentiment()
    {
        if (Positive > Neutral && Positive > Negative)
        {
            return "Positive";
        }
        if (Negative > Neutral && Negative > Positive)
        {
            return "Negative";
        }
        return "Neutral";
    }

    public bool IsPositive() => OverallSentiment == "Positive";
    public bool IsNegative() => OverallSentiment == "Negative";
    public bool IsNeutral() => OverallSentiment == "Neutral";
}
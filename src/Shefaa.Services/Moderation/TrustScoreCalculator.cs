namespace Shefaa.Services.Moderation;

/// <summary>Pure trust-score rule (BE1-13), kept free of I/O so it can be unit tested.</summary>
public static class TrustScoreCalculator
{
    /// <summary>
    /// Score from 0 to 100. Each rating (1–5) maps linearly to 0–100 and the ratings are averaged.
    /// A user with no ratings starts at a neutral 50. Each upheld report subtracts 10. The result is clamped to 0–100.
    /// </summary>
    public static decimal Calculate(IReadOnlyCollection<int> ratings, int upheldReports)
    {
        decimal baseScore = ratings.Count == 0
            ? 50m
            : (decimal)ratings.Average(r => (r - 1) * 25.0);

        var score = baseScore - 10m * upheldReports;
        return Math.Clamp(Math.Round(score, 2), 0m, 100m);
    }
}

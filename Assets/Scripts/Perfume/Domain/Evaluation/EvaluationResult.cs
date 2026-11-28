using System;
using System.Collections.Generic;

public sealed class EvaluationResult
{
    public static EvaluationResult None { get; } = new EvaluationResult(
        0f, 0, 0f, 0f, 0f, null, 0, Array.Empty<ScentFamily>(), 0);

    public float Score { get; }
    public int Stars { get; }
    public float Similarity { get; }
    public float AvoidedPenalty { get; }
    public float DominancePenalty { get; }
    public ScentFamily? DominantFamily { get; }
    public int TotalDrops { get; }
    public IReadOnlyList<ScentFamily> FeedbackKeys { get; }
    public int Payout { get; }

    public EvaluationResult(
        float score,
        int stars,
        float similarity,
        float avoidedPenalty,
        float dominancePenalty,
        ScentFamily? dominantFamily,
        int totalDrops,
        IEnumerable<ScentFamily> feedbackKeys,
        int payout = 0)
    {
        if (totalDrops < 0)
            throw new ArgumentOutOfRangeException(nameof(totalDrops));
        if (payout < 0)
            throw new ArgumentOutOfRangeException(nameof(payout));

        Score = Math.Clamp(score, 0f, 1f);
        Stars = Math.Clamp(stars, 0, 3);
        Similarity = Math.Clamp(similarity, 0f, 1f);
        AvoidedPenalty = Math.Clamp(avoidedPenalty, 0f, 1f);
        DominancePenalty = Math.Clamp(dominancePenalty, 0f, 1f);
        DominantFamily = dominantFamily;
        TotalDrops = totalDrops;
        FeedbackKeys = CopyKeys(feedbackKeys);
        Payout = payout;
    }

    static IReadOnlyList<ScentFamily> CopyKeys(IEnumerable<ScentFamily> keys)
    {
        var result = new List<ScentFamily>();
        if (keys != null)
        {
            foreach (ScentFamily key in keys)
            {
                if (!result.Contains(key))
                    result.Add(key);
            }
        }
        return result.AsReadOnly();
    }
}

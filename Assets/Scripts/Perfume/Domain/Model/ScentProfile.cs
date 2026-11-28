using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;

public sealed class ScentProfile : IEquatable<ScentProfile>
{
    public static ScentProfile Empty { get; } =
        new ScentProfile(Array.Empty<KeyValuePair<ScentFamily, float>>());

    readonly ReadOnlyDictionary<ScentFamily, float> weights;

    public IReadOnlyDictionary<ScentFamily, float> Weights => weights;
    public bool IsEmpty => weights.Count == 0;

    public ScentProfile(IEnumerable<KeyValuePair<ScentFamily, float>> source)
    {
        var acc = new Dictionary<ScentFamily, float>();

        if (source != null)
        {
            foreach (KeyValuePair<ScentFamily, float> pair in source)
            {
                if (!Enum.IsDefined(typeof(ScentFamily), pair.Key))
                    continue;
                if (!float.IsFinite(pair.Value) || pair.Value <= 0f)
                    continue;

                acc.TryGetValue(pair.Key, out float current);
                acc[pair.Key] = current + pair.Value;
            }
        }

        weights = new ReadOnlyDictionary<ScentFamily, float>(Normalize(acc));
    }

    static Dictionary<ScentFamily, float> Normalize(Dictionary<ScentFamily, float> source)
    {
        float sum = 0f;
        foreach (float value in source.Values)
            sum += value;

        if (sum <= 0f)
            return new Dictionary<ScentFamily, float>();

        var result = new Dictionary<ScentFamily, float>(source.Count);
        foreach (KeyValuePair<ScentFamily, float> pair in source)
            result[pair.Key] = pair.Value / sum;

        return result;
    }

    public float Get(ScentFamily family)
    {
        return weights.TryGetValue(family, out float value) ? value : 0f;
    }

    public static ScentProfile Combine(IEnumerable<ProfilePart> parts)
    {
        if (parts == null)
            throw new ArgumentNullException(nameof(parts));

        var acc = new Dictionary<ScentFamily, float>();

        foreach (ProfilePart part in parts)
        {
            if (part.Profile == null || part.Profile.IsEmpty)
                continue;
            if (part.Amount <= 0f)
                continue;

            foreach (KeyValuePair<ScentFamily, float> pair in part.Profile.Weights)
            {
                acc.TryGetValue(pair.Key, out float current);
                acc[pair.Key] = current + pair.Value * part.Amount;
            }
        }

        return acc.Count == 0 ? Empty : new ScentProfile(acc);
    }

    public float SimilarityTo(ScentProfile target)
    {
        if (target == null)
            throw new ArgumentNullException(nameof(target));

        if (target.IsEmpty)
            return 1f;
        if (IsEmpty)
            return 0f;

        float dot = 0f;
        float normA = 0f;
        float normB = 0f;

        foreach (KeyValuePair<ScentFamily, float> pair in weights)
        {
            dot += pair.Value * target.Get(pair.Key);
            normA += pair.Value * pair.Value;
        }

        foreach (KeyValuePair<ScentFamily, float> pair in target.weights)
            normB += pair.Value * pair.Value;

        if (normA <= 0f || normB <= 0f)
            return 0f;

        float cosine = dot / (MathF.Sqrt(normA) * MathF.Sqrt(normB));
        return Math.Clamp(cosine, 0f, 1f);
    }

    public bool Equals(ScentProfile other)
    {
        if (other is null)
            return false;
        if (ReferenceEquals(this, other))
            return true;
        if (weights.Count != other.weights.Count)
            return false;

        foreach (KeyValuePair<ScentFamily, float> pair in weights)
        {
            if (!other.weights.TryGetValue(pair.Key, out float value))
                return false;
            if (MathF.Abs(value - pair.Value) > 1e-5f)
                return false;
        }

        return true;
    }

    public override bool Equals(object obj) => Equals(obj as ScentProfile);

    public override int GetHashCode()
    {
        unchecked
        {
            int hash = 17;
            foreach (KeyValuePair<ScentFamily, float> pair in weights.OrderBy(p => p.Key))
                hash = hash * 31 + pair.Key.GetHashCode();
            return hash;
        }
    }

    public override string ToString()
    {
        var parts = weights
            .OrderByDescending(p => p.Value)
            .Select(p => $"{p.Key} {p.Value:0.00}");

        string result = string.Join(", ", parts);
        return result.Length == 0 ? "(empty)" : result;
    }
}

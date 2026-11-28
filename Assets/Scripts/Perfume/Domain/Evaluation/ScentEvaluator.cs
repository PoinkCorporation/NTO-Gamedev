using System;
using System.Collections.Generic;
using Ink.Parsed;
using UnityEngine.Animations;

public sealed class ScentEvaluator
{
    readonly ScentDatabase database;

    public ScentEvaluator(ScentDatabase database)
    {
        this.database = database ?? throw new ArgumentNullException(nameof(database));
    }

    public EvaluationResult Evaluate(Recipe recipe, ClientRequest request)
    {
        if (recipe == null)
            throw new ArgumentNullException(nameof(recipe));

        if (request == null)
            throw new ArgumentNullException(nameof(request));

        if (recipe.IsEmpty)
            return EvaluationResult.None;

        ScentProfile blend = recipe.Blend();
        ScentProfile desired = request.Desired;

        float similarity = blend.SimilarityTo(desired);

        float avoidedPenalty = CalculateAvoidedPenalty(recipe, request);
        float dominancePenalty = CalculateDominancePenalty(recipe);

        float score = Math.Clamp(
            similarity - avoidedPenalty - dominancePenalty,
            0f,
            1f);

        int stars = database.GetStars(score);

        int payout = (int)(score * request.BaseFee);
        if (stars < request.MinStars)
            payout = 0;

        Ingredient dominant = recipe.Dominant();

        IReadOnlyList<ScentFamily> feedbackKeys =
            BuildFeedbackKeys(blend, desired);

        return new EvaluationResult(
            score,
            stars,
            similarity,
            avoidedPenalty,
            dominancePenalty,
            dominant?.Family,
            recipe.TotalDrops,
            feedbackKeys,
            payout);
    }
    
    float CalculateAvoidedPenalty(Recipe recipe, ClientRequest request)
    {
        var families = new HashSet<ScentFamily>();

        foreach (RecipeEntry entry in recipe.Entries)
        {
            ScentFamily family = entry.Ingredient.Family;

            if (request.IsAvoided(family))
                families.Add(family);
        }

        return database.AvoidedFamilyPenalty * families.Count;
    }

    float CalculateDominantShare(Recipe recipe)
    {
        float totalWeight = 0f;
        float maxWeight = 0f;

        foreach (RecipeEntry entry in recipe.Entries)
        {
            float weight = entry.Drops * entry.Ingredient.Strength;
            totalWeight += weight;

            if (weight > maxWeight)
                maxWeight = weight;
        }

        if (totalWeight <= 0f)
            return 0f;

        return Math.Clamp(maxWeight / totalWeight, 0f, 1f);
    }

    float CalculateDominancePenalty(Recipe recipe)
    {
        float share = CalculateDominantShare(recipe);

        return share > database.DominanceShare
            ? database.DominancePenalty
            : 0f;
    }

    IReadOnlyList<ScentFamily> BuildFeedbackKeys(ScentProfile blend, ScentProfile desired)
    {
        if (desired.IsEmpty)
            return Array.Empty<ScentFamily>();

        var keys = new HashSet<ScentFamily>();

        foreach (ScentFamily key in blend.Weights.Keys)
            keys.Add(key);

        foreach (ScentFamily key in desired.Weights.Keys)
            keys.Add(key);

        var feedback = new List<(ScentFamily Key, float Difference)>();

        foreach (ScentFamily key in keys)
        {
            float difference = MathF.Abs(blend.Get(key) - desired.Get(key));

            if (difference > database.FeedbackThreshold)
                feedback.Add((key, difference));
        }

        feedback.Sort((a, b) =>
        {
            int byDifference = b.Difference.CompareTo(a.Difference);
            return byDifference != 0
                ? byDifference
                : a.Key.CompareTo(b.Key);
        });

        var result = new ScentFamily[feedback.Count];

        for (int i = 0; i < feedback.Count; i++)
            result[i] = feedback[i].Key;

        return result;
    }
}
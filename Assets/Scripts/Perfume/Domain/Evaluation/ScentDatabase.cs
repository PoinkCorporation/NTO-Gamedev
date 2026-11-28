using System;
using System.Collections.Generic;

public sealed class ScentDatabase
{
    readonly Dictionary<string, Ingredient> ingredientsById;      // словарь игредиентов и их id для быстрого поиска
    readonly IReadOnlyList<Ingredient> ingredients;               // список ингредиентов

    public IReadOnlyList<Ingredient> Ingredients => ingredients;
    public IReadOnlyList<float> StarThresholds { get; }           // пороги score для 1, 2 и 3 звезд
    public float FeedbackThreshold { get; }                       // минимальная разница для ноты между смесью и желанием, чтобы появилась подсказка
    public float AvoidedFamilyPenalty { get; }                    // штраф за каждое использование нелюбимого семейства
    public float DominancePenalty { get; }                        // штраф если один ингредиент преобладает в рецепте на определённое количество процентов
    public float DominanceShare { get; }                          // определённое количество процентов, чтобы начислить штраф за доминантный ингредиент

    public ScentDatabase(
        IEnumerable<Ingredient> ingredients,
        IEnumerable<float> starThresholds = null,
        float feedbackThreshold = 0.15f,
        float avoidedFamilyPenalty = 0.15f,
        float dominancePenalty = 0.10f,
        float dominanceShare = 0.60f)
    {
        if (ingredients == null)
            throw new ArgumentNullException(nameof(ingredients));

        var list = new List<Ingredient>();
        var map = new Dictionary<string, Ingredient>(StringComparer.Ordinal);

        foreach (Ingredient ingredient in ingredients)
        {
            if (ingredient == null)
                throw new ArgumentException("Ingredient cannot be null.", nameof(ingredients));
            
            if (map.ContainsKey(ingredient.Id))
                throw new ArgumentException($"Duplicate ingredient id: {ingredient.Id}.", nameof(ingredients));

            map.Add(ingredient.Id, ingredient);
            list.Add(ingredient);
        }

        if (!float.IsFinite(feedbackThreshold) || feedbackThreshold < 0f || feedbackThreshold > 1f)
            throw new ArgumentOutOfRangeException(nameof(feedbackThreshold));
        
        if (!float.IsFinite(avoidedFamilyPenalty) || avoidedFamilyPenalty < 0f)
            throw new ArgumentOutOfRangeException(nameof(avoidedFamilyPenalty));
        
        if (!float.IsFinite(dominancePenalty) || dominancePenalty < 0f)
            throw new ArgumentOutOfRangeException(nameof(dominancePenalty));
        
        if (!float.IsFinite(dominanceShare) || dominanceShare < 0f || dominanceShare > 1f)
            throw new ArgumentOutOfRangeException(nameof(dominanceShare));

        var thresholds = new List<float>();
        if (starThresholds == null)
        {
            thresholds.Add(0.40f);
            thresholds.Add(0.65f);
            thresholds.Add(0.85f);
        }
        else
        {
            foreach (float threshold in starThresholds)
            {
                if (!float.IsFinite(threshold) || threshold < 0f || threshold > 1f)
                    throw new ArgumentOutOfRangeException(nameof(starThresholds));

                thresholds.Add(threshold);
            }

            if (thresholds.Count != 3)
                throw new ArgumentException("Exactly three star thresholds are required.", nameof(starThresholds));

            thresholds.Sort();
        }

        StarThresholds = thresholds.AsReadOnly();
        FeedbackThreshold = feedbackThreshold;
        AvoidedFamilyPenalty = avoidedFamilyPenalty;
        DominancePenalty = dominancePenalty;
        DominanceShare = dominanceShare;
        ingredientsById = map;
        this.ingredients = list.AsReadOnly();
    }

    public Ingredient Get(string id)
    {
        return TryGet(id, out Ingredient ingredient) ? ingredient : null;
    }

    public bool TryGet(string id, out Ingredient ingredient)
    {
        if (string.IsNullOrWhiteSpace(id))
        {
            ingredient = null;
            return false;
        }

        return ingredientsById.TryGetValue(id.Trim(), out ingredient);
    }

    public bool Contains(string id)
    {
        return !string.IsNullOrWhiteSpace(id) && ingredientsById.ContainsKey(id.Trim());
    }

    public int GetStars(float score)
    {
        if (!float.IsFinite(score))
            return 0;

        for (int i = StarThresholds.Count - 1; i >= 0; i--)
        {
            if (score >= StarThresholds[i])
                return i + 1;
        }

        return 0;
    }
}

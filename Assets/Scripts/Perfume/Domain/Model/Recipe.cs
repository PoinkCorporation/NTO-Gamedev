using System;
using System.Collections.Generic;

public sealed class Recipe
{
    readonly List<RecipeEntry> entries = new List<RecipeEntry>();
    readonly IReadOnlyList<RecipeEntry> entriesView;

    public Recipe()
    {
        entriesView = entries.AsReadOnly();
    }

    public IReadOnlyList<RecipeEntry> Entries => entriesView;
    public bool IsEmpty => entries.Count == 0;
    public int Count => entries.Count;

    public int TotalDrops
    {
        get
        {
            int total = 0;
            foreach (RecipeEntry entry in entries)
                total += entry.Drops;
            return total;
        }
    }

    public bool Add(Ingredient ingredient, int drops)
    {
        if (ingredient == null)
            return false;

        if (drops < RecipeEntry.MinAllowedDrops || drops > RecipeEntry.MaxAllowedDrops)
            return false;

        if (IndexOf(ingredient) >= 0)
            return false;

        entries.Add(new RecipeEntry(ingredient, drops));
        return true;
    }

    public bool Remove(Ingredient ingredient)
    {
        int index = IndexOf(ingredient);
        if (index < 0)
            return false;

        entries.RemoveAt(index);
        return true;
    }

    public bool SetDrops(Ingredient ingredient, int drops)
    {
        int index = IndexOf(ingredient);
        if (index < 0)
            return false;

        int clamped = Math.Clamp(drops, RecipeEntry.MinAllowedDrops, RecipeEntry.MaxAllowedDrops);
        RecipeEntry current = entries[index];
        entries[index] = new RecipeEntry(current.Ingredient, clamped);
        return true;
    }

    public RecipeEntry? GetEntry(Ingredient ingredient)
    {
        int index = IndexOf(ingredient);
        return index >= 0 ? entries[index] : (RecipeEntry?)null;
    }

    public Ingredient Dominant()
    {
        Ingredient dominant = null;
        float bestWeight = float.NegativeInfinity;
        int bestDrops = -1;

        foreach (RecipeEntry entry in entries)
        {
            float weight = entry.Drops * entry.Ingredient.Strength;
            bool better = dominant == null
                || weight > bestWeight
                || (weight == bestWeight && entry.Drops > bestDrops)
                || (weight == bestWeight
                    && entry.Drops == bestDrops
                    && string.CompareOrdinal(entry.Ingredient.Id, dominant.Id) < 0); // CompareOrdinal нужен, чтобы результат был детерминированный (жёстко определённый и независимый от порядка ингредиентов в рецепте)

            if (!better)
                continue;

            dominant = entry.Ingredient;
            bestWeight = weight;
            bestDrops = entry.Drops;
        }

        return dominant;
    }

    public ScentProfile Blend()
    {
        if (entries.Count == 0)
            return ScentProfile.Empty;

        var parts = new List<ProfilePart>(entries.Count);
        foreach (RecipeEntry entry in entries)
        {
            float amount = entry.Drops * entry.Ingredient.Strength;
            if (amount <= 0f)
                continue;

            parts.Add(new ProfilePart(entry.Ingredient.Profile, amount));
        }

        return parts.Count == 0 ? ScentProfile.Empty : ScentProfile.Combine(parts);
    }

    public IngredientTint BlendTint()
    {
        float totalWeight = 0f;
        float r = 0f;
        float g = 0f;
        float b = 0f;

        foreach (RecipeEntry entry in entries)
        {
            float amount = entry.Drops * entry.Ingredient.Strength;
            if (amount <= 0f)
                continue;

            IngredientTint tint = entry.Ingredient.Tint ?? IngredientTint.White;
            totalWeight += amount;
            r += tint.R * amount;
            g += tint.G * amount;
            b += tint.B * amount;
        }

        if (totalWeight <= 0f)
            return null;

        return new IngredientTint(r / totalWeight, g / totalWeight, b / totalWeight);
    }

    int IndexOf(Ingredient ingredient)
    {
        if (ingredient == null)
            return -1;

        for (int i = 0; i < entries.Count; i++)
        {
            if (entries[i].Ingredient.Equals(ingredient))
                return i;
        }

        return -1;
    }
}
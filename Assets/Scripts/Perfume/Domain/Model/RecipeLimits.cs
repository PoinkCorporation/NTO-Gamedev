using System;

public sealed class RecipeLimits
{
    public static RecipeLimits Default { get; } = new RecipeLimits(
        maxIngredients: 6,
        minDrops: RecipeEntry.MinAllowedDrops,
        maxDrops: RecipeEntry.MaxAllowedDrops,
        dropBudget: 9);

    public int MaxIngredients { get; }
    public int MinDrops { get; }
    public int MaxDrops { get; }
    public int DropBudget { get; }

    public RecipeLimits(
        int maxIngredients = 6,
        int minDrops = RecipeEntry.MinAllowedDrops,
        int maxDrops = RecipeEntry.MaxAllowedDrops,
        int dropBudget = 9)
    {
        if (maxIngredients < 1)
            throw new ArgumentOutOfRangeException(nameof(maxIngredients));

        if (minDrops < RecipeEntry.MinAllowedDrops || minDrops > RecipeEntry.MaxAllowedDrops)
            throw new ArgumentOutOfRangeException(nameof(minDrops));

        if (maxDrops < minDrops || maxDrops > RecipeEntry.MaxAllowedDrops)
            throw new ArgumentOutOfRangeException(nameof(maxDrops));

        long minBudget = minDrops;
        long maxBudget = (long)maxIngredients * maxDrops;

        if (dropBudget < minBudget || dropBudget > maxBudget)
            throw new ArgumentOutOfRangeException(nameof(dropBudget));

        MaxIngredients = maxIngredients;
        MinDrops = minDrops;
        MaxDrops = maxDrops;
        DropBudget = dropBudget;
    }
}

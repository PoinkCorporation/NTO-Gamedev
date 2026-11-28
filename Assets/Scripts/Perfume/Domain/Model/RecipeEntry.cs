using System;

public readonly struct RecipeEntry
{
    public const int MinAllowedDrops = 1;
    public const int MaxAllowedDrops = 5;

    public Ingredient Ingredient { get; }
    public int Drops { get; }

    public RecipeEntry(Ingredient ingredient, int drops)
    {
        if (ingredient == null)
            throw new ArgumentNullException(nameof(ingredient));
        
        if (drops < MinAllowedDrops || drops > MaxAllowedDrops)
            throw new ArgumentOutOfRangeException(nameof(drops));

        Ingredient = ingredient;
        Drops = drops;
    }
}
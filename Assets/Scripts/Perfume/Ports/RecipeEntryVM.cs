public readonly struct RecipeEntryVM
{
    public string IngredientId { get; }
    public string Name { get; }
    public int Drops { get; }

    public RecipeEntryVM(string ingredientId, string name, int drops)
    {
        IngredientId = ingredientId ?? string.Empty;
        Name = name ?? string.Empty;
        Drops = drops;
    }
}

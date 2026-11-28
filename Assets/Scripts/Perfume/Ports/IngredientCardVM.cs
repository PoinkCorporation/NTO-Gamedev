public sealed class IngredientCardVM
{
    public string Id { get; }
    public string Name { get; }
    public string Description { get; }

    public IngredientCardVM(string id, string name, string description)
    {
        Id = id ?? string.Empty;
        Name = name ?? string.Empty;
        Description = description ?? string.Empty;
    }
}

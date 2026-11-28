using System.Collections.Generic;

public interface IIngredientCatalog
{
    IReadOnlyList<IngredientCardVM> Cards { get; }
    bool TryGet(string ingredientId, out Ingredient ingredient);
}

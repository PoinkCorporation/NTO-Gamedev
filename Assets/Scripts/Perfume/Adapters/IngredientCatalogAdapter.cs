using System;
using System.Collections.Generic;

public sealed class IngredientCatalogAdapter : IIngredientCatalog
{
    readonly Dictionary<string, Ingredient> byId;
    readonly IngredientCardVM[] cards;

    public IngredientCatalogAdapter(IReadOnlyList<Ingredient> ingredients)
    {
        byId = new Dictionary<string, Ingredient>(StringComparer.Ordinal);
        var cardList = new List<IngredientCardVM>();

        if (ingredients != null)
        {
            for (int i = 0; i < ingredients.Count; i++)
            {
                Ingredient ingredient = ingredients[i];
                if (ingredient == null || string.IsNullOrWhiteSpace(ingredient.Id))
                    continue;
                if (byId.ContainsKey(ingredient.Id))
                    continue;

                byId.Add(ingredient.Id, ingredient);
                cardList.Add(new IngredientCardVM(ingredient.Id, ingredient.Id, ingredient.Description));
            }
        }

        cards = cardList.ToArray();
    }

    public IReadOnlyList<IngredientCardVM> Cards => cards;

    public bool TryGet(string ingredientId, out Ingredient ingredient)
    {
        if (string.IsNullOrWhiteSpace(ingredientId))
        {
            ingredient = null;
            return false;
        }

        return byId.TryGetValue(ingredientId, out ingredient);
    }
}

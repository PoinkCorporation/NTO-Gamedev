using System;
using UnityEngine;

public sealed class IngredientViewData
{
    public Ingredient Ingredient { get; }
    public Sprite Sprite { get; }

    public IngredientViewData(Ingredient ingredient, Sprite sprite)
    {
        if (ingredient == null)
            throw new ArgumentNullException(nameof(ingredient));

        Ingredient = ingredient;
        Sprite = sprite;
    }
}

using System;
using UnityEngine;

[CreateAssetMenu(fileName = "Ingredient", menuName = "Scriptable Objects/IngredientSO")]
public class IngredientSO : ScriptableObject
{
    public string Id;
    public string Description;
    public ScentFamily Family;
    [Range(0f, 1f)] public float Strength = 1f;
    public ScentProfileSO Profile;
    public Color LiquidTint = Color.white;
    public Sprite Icon;

    public Ingredient ToDomain()
    {
        if (Profile == null)
            throw new InvalidOperationException($"Ingredient '{name}' has no profile assigned.");

        var tint = new IngredientTint(LiquidTint.r, LiquidTint.g, LiquidTint.b);
        return new Ingredient(Id, Description, Family, Strength, Profile.ToDomain(), tint);
    }
}

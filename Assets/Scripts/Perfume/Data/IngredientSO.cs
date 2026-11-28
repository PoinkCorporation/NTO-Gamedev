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

    public bool TryToDomain(DataValidationReport report, out Ingredient ingredient)
    {
        report ??= new DataValidationReport();
        string source = name;

        if (string.IsNullOrWhiteSpace(Id))
            report.AddError(source, "Id", "Ingredient id is required.");

        if (Profile == null)
            report.AddError(source, "Profile", "Ingredient profile is required.");

        if (report.HasErrors)
        {
            ingredient = null;
            return false;
        }

        try
        {
            var tint = new IngredientTint(LiquidTint.r, LiquidTint.g, LiquidTint.b);
            ingredient = new Ingredient(Id, Description, Family, Strength, Profile.ToDomain(), tint);
            return true;
        }
        catch (Exception ex)
        {
            report.AddError(source, "ToDomain", ex.Message);
            ingredient = null;
            return false;
        }
    }

    public Ingredient ToDomain()
    {
        DataValidationReport report = new DataValidationReport();
        if (TryToDomain(report, out Ingredient ingredient))
            return ingredient;

        throw new InvalidOperationException(report.Summary());
    }

    void OnValidate()
    {
        if (string.IsNullOrWhiteSpace(Id))
            Debug.LogWarning($"{name}: Id is empty.", this);
        if (Profile == null)
            Debug.LogWarning($"{name}: Profile is missing.", this);
        if (Icon == null)
            Debug.LogWarning($"{name}: Icon is missing.", this);
    }
}

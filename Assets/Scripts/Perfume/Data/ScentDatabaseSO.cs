using System;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "ScentDatabase", menuName = "Scriptable Objects/ScentDatabaseSO")]
public class ScentDatabaseSO : ScriptableObject
{
    public IngredientSO[] Ingredients;
    public float[] StarThresholds;

    [Range(0f, 1f)] public float FeedbackThreshold = 0.15f;
    [Min(0f)] public float AvoidedFamilyPenalty = 0.15f;
    [Min(0f)] public float DominancePenalty = 0.10f;
    [Range(0f, 1f)] public float DominanceShare = 0.60f;

    public ScentDatabase Build()
    {
        var ingredients = new List<Ingredient>();

        if (Ingredients != null)
        {
            foreach (IngredientSO ingredient in Ingredients)
            {
                if (ingredient == null)
                    throw new InvalidOperationException($"{name} has an empty ingredient slot.");

                ingredients.Add(ingredient.ToDomain());
            }
        }

        IEnumerable<float> thresholds = null;
        if (StarThresholds != null && StarThresholds.Length > 0)
            thresholds = StarThresholds;

        return new ScentDatabase(
            ingredients,
            thresholds,
            FeedbackThreshold,
            AvoidedFamilyPenalty,
            DominancePenalty,
            DominanceShare);
    }
}

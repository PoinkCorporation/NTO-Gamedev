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
        DataValidationReport report = new DataValidationReport();
        if (TryBuild(report, out ScentDatabase database))
            return database;

        throw new InvalidOperationException(report.Summary());
    }

    public bool TryBuild(DataValidationReport report, out ScentDatabase database)
    {
        return TryBuild(report, out database, out _);
    }

    public bool TryBuild(DataValidationReport report, out ScentDatabase database, out List<IngredientSO> validSources)
    {
        report ??= new DataValidationReport();
        var ingredients = new List<Ingredient>();
        validSources = new List<IngredientSO>();
        var seenIds = new HashSet<string>(StringComparer.Ordinal);

        if (Ingredients != null)
        {
            for (int i = 0; i < Ingredients.Length; i++)
            {
                IngredientSO ingredientSo = Ingredients[i];
                if (ingredientSo == null)
                {
                    report.AddWarning(name, $"Ingredients[{i}]", "Empty ingredient slot skipped.");
                    continue;
                }

                var ingredientReport = new DataValidationReport();
                if (!ingredientSo.TryToDomain(ingredientReport, out Ingredient ingredient))
                {
                    report.AddRange(ingredientReport);
                    report.AddWarning(ingredientSo.name, "Ingredient", "Ingredient skipped due to invalid configuration.");
                    continue;
                }

                string id = ingredient.Id;
                if (!seenIds.Add(id))
                {
                    report.AddWarning(ingredientSo.name, "Id", $"Duplicate ingredient id '{id}' skipped.");
                    continue;
                }

                report.AddRange(ingredientReport);

                ingredients.Add(ingredient);
                validSources.Add(ingredientSo);
            }
        }

        if (ingredients.Count == 0)
            report.AddError(name, "Ingredients", "Scent database has no valid ingredients.");

        IEnumerable<float> thresholds = null;
        if (StarThresholds != null && StarThresholds.Length == 3)
        {
            bool valid = true;
            var sorted = new List<float>(StarThresholds);
            sorted.Sort();
            for (int i = 0; i < sorted.Count; i++)
            {
                if (!float.IsFinite(sorted[i]) || sorted[i] < 0f || sorted[i] > 1f)
                {
                    valid = false;
                    break;
                }
            }

            if (valid) thresholds = sorted;
            else report.AddWarning(name, "StarThresholds", "Invalid star thresholds, defaults will be used.");
        }
        else if (StarThresholds != null && StarThresholds.Length > 0)
        {
            report.AddWarning(name, "StarThresholds", "Expected 3 thresholds, defaults will be used.");
        }

        ValidateTuning(report);

        if (report.HasErrors)
        {
            database = null;
            validSources.Clear();
            return false;
        }

        try
        {
            database = new ScentDatabase(
                ingredients,
                thresholds,
                FeedbackThreshold,
                AvoidedFamilyPenalty,
                DominancePenalty,
                DominanceShare);
            return true;
        }
        catch (Exception ex)
        {
            report.AddError(name, "Build", ex.Message);
            database = null;
            validSources.Clear();
            return false;
        }
    }

    void ValidateTuning(DataValidationReport report)
    {
        if (!float.IsFinite(FeedbackThreshold) || FeedbackThreshold < 0f || FeedbackThreshold > 1f)
            report.AddError(name, "FeedbackThreshold", "FeedbackThreshold must be in range 0..1.");
        if (!float.IsFinite(AvoidedFamilyPenalty) || AvoidedFamilyPenalty < 0f)
            report.AddError(name, "AvoidedFamilyPenalty", "AvoidedFamilyPenalty must be finite and >= 0.");
        if (!float.IsFinite(DominancePenalty) || DominancePenalty < 0f)
            report.AddError(name, "DominancePenalty", "DominancePenalty must be finite and >= 0.");
        if (!float.IsFinite(DominanceShare) || DominanceShare <= 0f || DominanceShare > 1f)
            report.AddError(name, "DominanceShare", "DominanceShare must be in range (0,1].");
    }

    void OnValidate()
    {
        if (StarThresholds != null && StarThresholds.Length > 0 && StarThresholds.Length != 3)
            Debug.LogWarning($"{name}: StarThresholds should contain exactly 3 values.", this);

        if (StarThresholds != null && StarThresholds.Length == 3)
        {
            for (int i = 0; i < StarThresholds.Length; i++)
            {
                float v = StarThresholds[i];
                if (!float.IsFinite(v) || v < 0f || v > 1f)
                    Debug.LogWarning($"{name}: StarThresholds[{i}] must be in range 0..1.", this);
            }
        }

        if (!float.IsFinite(FeedbackThreshold) || FeedbackThreshold < 0f || FeedbackThreshold > 1f)
            Debug.LogWarning($"{name}: FeedbackThreshold must be in range 0..1.", this);
        if (!float.IsFinite(AvoidedFamilyPenalty) || AvoidedFamilyPenalty < 0f)
            Debug.LogWarning($"{name}: AvoidedFamilyPenalty must be finite and >= 0.", this);
        if (!float.IsFinite(DominancePenalty) || DominancePenalty < 0f)
            Debug.LogWarning($"{name}: DominancePenalty must be finite and >= 0.", this);
        if (!float.IsFinite(DominanceShare) || DominanceShare <= 0f || DominanceShare > 1f)
            Debug.LogWarning($"{name}: DominanceShare must be in range (0,1].", this);

        if (Ingredients == null) return;
        var ids = new HashSet<string>(StringComparer.Ordinal);
        for (int i = 0; i < Ingredients.Length; i++)
        {
            IngredientSO ingredient = Ingredients[i];
            if (ingredient == null)
            {
                Debug.LogWarning($"{name}: Ingredients[{i}] is empty.", this);
                continue;
            }

            if (string.IsNullOrWhiteSpace(ingredient.Id))
                Debug.LogWarning($"{name}: Ingredient '{ingredient.name}' has empty Id.", this);
            else if (!ids.Add(ingredient.Id.Trim()))
                Debug.LogWarning($"{name}: Duplicate ingredient id '{ingredient.Id}'.", this);

            if (ingredient.Profile == null)
                Debug.LogWarning($"{name}: Ingredient '{ingredient.name}' has no profile.", this);
        }
    }
}

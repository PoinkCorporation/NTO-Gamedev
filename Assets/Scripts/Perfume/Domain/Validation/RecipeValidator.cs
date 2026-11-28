using System;
using System.Collections.Generic;

public sealed class RecipeValidator
{
    public ValidationReport Validate(Recipe recipe, ClientRequest request)
    {
        if (recipe == null)
            throw new ArgumentNullException(nameof(recipe));

        if (request == null)
            throw new ArgumentNullException(nameof(request));

        var errors = new List<RecipeError>();
        RecipeLimits limits = request.Limits;

        if (recipe.IsEmpty)
        {
            errors.Add(new RecipeError(
                RecipeErrorCode.NoIngredients,
                "Recipe must contain at least one ingredient."));
            return new ValidationReport(errors);
        }

        ValidateStructure(recipe, limits, errors);
        ValidateEntries(recipe, limits, errors);
        ValidateBudget(recipe, limits, errors);

        return new ValidationReport(errors);
    }

    void ValidateStructure(Recipe recipe, RecipeLimits limits, List<RecipeError> errors)
    {
        if (recipe.Count > limits.MaxIngredients)
        {
            errors.Add(new RecipeError(
                RecipeErrorCode.TooManyIngredients,
                $"Recipe has too many ingredients: {recipe.Count}/{limits.MaxIngredients}."));
        }
    }

    void ValidateEntries(Recipe recipe, RecipeLimits limits, List<RecipeError> errors)
    {
        var seenIds = new HashSet<string>(StringComparer.Ordinal);

        foreach (RecipeEntry entry in recipe.Entries)
            ValidateEntry(entry, limits, seenIds, errors);
    }

    void ValidateEntry(
        RecipeEntry entry,
        RecipeLimits limits,
        HashSet<string> seenIds,
        List<RecipeError> errors)
    {
        string id = entry.Ingredient.Id;

        if (!seenIds.Add(id))
        {
            errors.Add(new RecipeError(
                RecipeErrorCode.DuplicateIngredient,
                $"Ingredient is duplicated: {id}.",
                id));
        }

        if (entry.Drops < limits.MinDrops || entry.Drops > limits.MaxDrops)
        {
            errors.Add(new RecipeError(
                RecipeErrorCode.DropsOutOfRange,
                $"Ingredient {id} has {entry.Drops} drops; allowed {limits.MinDrops}..{limits.MaxDrops}.",
                id));
        }
    }

    void ValidateBudget(Recipe recipe, RecipeLimits limits, List<RecipeError> errors)
    {
        int totalDrops = recipe.TotalDrops;

        if (totalDrops < limits.DropBudget)
        {
            errors.Add(new RecipeError(
                RecipeErrorCode.DropBudgetNotSpent,
                $"Drop budget not spent: {totalDrops}/{limits.DropBudget}."));
        }
        else if (totalDrops > limits.DropBudget)
        {
            errors.Add(new RecipeError(
                RecipeErrorCode.DropBudgetExceeded,
                $"Drop budget exceeded: {totalDrops}/{limits.DropBudget}."));
        }
    }
}

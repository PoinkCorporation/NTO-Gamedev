using System;
using System.Collections.Generic;

public sealed class ValidationReport
{
    readonly List<RecipeError> errors;

    public IReadOnlyList<RecipeError> Errors => errors;
    public bool IsValid => errors.Count == 0;
    public int ErrorCount => errors.Count;
    public string Summary { get; }

    public ValidationReport(IEnumerable<RecipeError> errors)
    {
        if (errors == null)
            throw new ArgumentNullException(nameof(errors));

        this.errors = new List<RecipeError>(errors);

        if (this.errors.Count == 0)
        {
            Summary = string.Empty;
            return;
        }

        var messages = new string[this.errors.Count];
        for (int i = 0; i < this.errors.Count; i++)
            messages[i] = this.errors[i].Message;

        Summary = string.Join(" ", messages);
    }

    public bool HasError(RecipeErrorCode code)
    {
        for (int i = 0; i < errors.Count; i++)
        {
            if (errors[i].Code == code)
                return true;
        }

        return false;
    }

    public bool HasIngredientError(string ingredientId)
    {
        if (string.IsNullOrWhiteSpace(ingredientId))
            return false;

        string id = ingredientId.Trim();
        for (int i = 0; i < errors.Count; i++)
        {
            if (string.Equals(errors[i].IngredientId, id, StringComparison.Ordinal))
                return true;
        }

        return false;
    }

    public static ValidationReport Valid { get; } =
        new ValidationReport(Array.Empty<RecipeError>());

    public override string ToString() => Summary;
}
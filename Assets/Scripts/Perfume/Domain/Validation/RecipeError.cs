using System;

public readonly struct RecipeError
{
    public RecipeErrorCode Code { get; }
    public string IngredientId { get; }
    public string Message { get; }

    public RecipeError(
        RecipeErrorCode code,
        string message,
        string ingredientId = null)
    {
        if (!Enum.IsDefined(typeof(RecipeErrorCode), code))
            throw new ArgumentOutOfRangeException(nameof(code));

        if (string.IsNullOrWhiteSpace(message))
            throw new ArgumentException("Error message is required.", nameof(message));

        Code = code;
        IngredientId = string.IsNullOrWhiteSpace(ingredientId)
            ? null
            : ingredientId.Trim();
        Message = message.Trim();
    }

    public override string ToString() => Message ?? string.Empty;
}
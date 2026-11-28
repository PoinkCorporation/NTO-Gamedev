using System;

public sealed class IngredientTint
{
    public float R { get; }
    public float G { get; }
    public float B { get; }

    public static IngredientTint White { get; } = new IngredientTint(1f, 1f, 1f);

    public IngredientTint(float r, float g, float b)
    {
        R = Math.Clamp(r, 0f, 1f);
        G = Math.Clamp(g, 0f, 1f);
        B = Math.Clamp(b, 0f, 1f);
    }
}

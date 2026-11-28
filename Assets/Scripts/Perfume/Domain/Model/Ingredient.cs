using System;
using System.Collections.Generic;
using System.Linq;

public sealed class Ingredient : IEquatable<Ingredient>
{
    public string Id { get; }
    public string Description;
    public ScentFamily Family { get; }
    public float Strength { get; }
    public ScentProfile Profile { get; }
    public IngredientTint Tint { get; }

    public Ingredient(
        string id,
        string description,
        ScentFamily family,
        float strength,
        ScentProfile profile,
        IngredientTint tint = null)
    {
        if (string.IsNullOrWhiteSpace(id))
            throw new ArgumentException("Ingredient id is required.", nameof(id));

        if (profile == null)
            throw new ArgumentNullException(nameof(profile));

        Id = id.Trim();
        Description = string.IsNullOrWhiteSpace(description) ? string.Empty : description.Trim();
        Family = family;
        Strength = Math.Clamp(strength, 0f, 1f);
        Profile = profile;
        Tint = tint ?? IngredientTint.White;
    }

    public bool Equals(Ingredient other)
    {
        return other != null && string.Equals(Id, other.Id, StringComparison.Ordinal);
    }

    public override bool Equals(object obj) => Equals(obj as Ingredient);

    public override int GetHashCode() => StringComparer.Ordinal.GetHashCode(Id);

    public override string ToString() => $"{Id} ({Family}, {Strength:0.00})";
}
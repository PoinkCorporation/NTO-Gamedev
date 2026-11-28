using System;

public readonly struct ProfilePart
{
    public ScentProfile Profile { get; }
    public float Amount { get; }

    public ProfilePart(ScentProfile profile, float amount)
    {
        if (profile == null)
            throw new ArgumentNullException(nameof(profile));
        if (!float.IsFinite(amount) || amount < 0f)
            throw new ArgumentOutOfRangeException(nameof(amount));

        Profile = profile;
        Amount = amount;
    }
}
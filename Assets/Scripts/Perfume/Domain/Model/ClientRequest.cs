using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;

public sealed class ClientRequest
{
    public string ClientId { get; }
    public ScentProfile Desired { get; }
    public RecipeLimits Limits { get; }
    public IReadOnlyCollection<ScentFamily> AvoidedFamilies { get; }
    public IReadOnlyCollection<ScentFamily> LikedFamilies { get; }
    public int BaseFee { get; }
    public int MinStars { get; }

    public ClientRequest(
        string clientId,
        ScentProfile desired,
        RecipeLimits limits = null,
        IEnumerable<ScentFamily> avoidedFamilies = null,
        IEnumerable<ScentFamily> likedFamilies = null,
        int baseFee = 0,
        int minStars = 0)
    {
        if (string.IsNullOrWhiteSpace(clientId))
            throw new ArgumentException("Client id is required.", nameof(clientId));
        if (desired == null)
            throw new ArgumentNullException(nameof(desired));
        if (baseFee < 0)
            throw new ArgumentOutOfRangeException(nameof(baseFee));

        ClientId = clientId.Trim();
        Desired = desired;
        Limits = limits ?? RecipeLimits.Default;
        AvoidedFamilies = CopyFamilies(avoidedFamilies);
        LikedFamilies = CopyFamilies(likedFamilies);
        BaseFee = baseFee;
        MinStars = Math.Clamp(minStars, 0, 3);
    }

    public bool IsAvoided(ScentFamily family) => AvoidedFamilies.Contains(family);

    public bool IsLiked(ScentFamily family)
    {
        return !IsAvoided(family) && LikedFamilies.Contains(family);
    }

    static IReadOnlyCollection<ScentFamily> CopyFamilies(IEnumerable<ScentFamily> source)
    {
        var result = new List<ScentFamily>();
        if (source != null)
        {
            foreach (ScentFamily family in source)
            {
                if (!result.Contains(family))
                    result.Add(family);
            }
        }
        return result.AsReadOnly();
    }
}

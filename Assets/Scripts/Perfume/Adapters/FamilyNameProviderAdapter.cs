using System;
using System.Collections.Generic;

public sealed class FamilyNameProviderAdapter : IFamilyNameProvider
{
    readonly Dictionary<ScentFamily, string> names;

    public FamilyNameProviderAdapter(FamilyDisplayConfigSO config)
    {
        names = new Dictionary<ScentFamily, string>();

        if (config?.Entries == null)
            return;

        for (int i = 0; i < config.Entries.Length; i++)
        {
            FamilyDisplayConfigSO.Entry entry = config.Entries[i];
            if (string.IsNullOrWhiteSpace(entry.DisplayName))
                continue;
            if (names.ContainsKey(entry.Family))
                continue;

            names.Add(entry.Family, entry.DisplayName.Trim());
        }
    }

    public string GetDisplayName(ScentFamily family)
    {
        return names.TryGetValue(family, out string name) ? name : family.ToString();
    }

    public string Join(IReadOnlyCollection<ScentFamily> families)
    {
        if (families == null || families.Count == 0)
            return "нет";

        var parts = new List<string>();
        foreach (ScentFamily family in families)
            parts.Add(GetDisplayName(family));

        return string.Join(", ", parts);
    }
}

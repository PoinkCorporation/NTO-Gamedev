using System;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "FamilyDisplayConfig", menuName = "Scriptable Objects/FamilyDisplayConfigSO")]
public class FamilyDisplayConfigSO : ScriptableObject
{
    [Serializable]
    public struct Entry
    {
        public ScentFamily Family;
        public string DisplayName;
    }

    public Entry[] Entries;

    public string GetDisplayName(ScentFamily family)
    {
        if (Entries != null)
        {
            for (int i = 0; i < Entries.Length; i++)
            {
                if (Entries[i].Family == family && !string.IsNullOrWhiteSpace(Entries[i].DisplayName))
                    return Entries[i].DisplayName.Trim();
            }
        }

        return family.ToString();
    }

    public string Join(IReadOnlyCollection<ScentFamily> families)
    {
        if (families == null || families.Count == 0)
            return "нет";

        var names = new List<string>();
        foreach (ScentFamily family in families)
            names.Add(GetDisplayName(family));

        return string.Join(", ", names);
    }

    void OnValidate()
    {
        if (Entries == null) return;

        var seen = new HashSet<ScentFamily>();
        for (int i = 0; i < Entries.Length; i++)
        {
            Entry entry = Entries[i];
            if (string.IsNullOrWhiteSpace(entry.DisplayName))
                Debug.LogWarning($"{name}: Empty display name for {entry.Family}.", this);
            if (!seen.Add(entry.Family))
                Debug.LogWarning($"{name}: Duplicate family entry {entry.Family}.", this);
        }

        Array families = Enum.GetValues(typeof(ScentFamily));
        foreach (ScentFamily family in families)
        {
            bool found = false;
            for (int i = 0; i < Entries.Length; i++)
            {
                if (Entries[i].Family == family && !string.IsNullOrWhiteSpace(Entries[i].DisplayName))
                {
                    found = true;
                    break;
                }
            }

            if (!found)
                Debug.LogWarning($"{name}: Missing display name for {family}.", this);
        }
    }
}

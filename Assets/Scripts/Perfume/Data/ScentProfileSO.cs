using System;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "ScentProfile", menuName = "Scriptable Objects/ScentProfileSO")]
public class ScentProfileSO : ScriptableObject
{
    [Serializable]
    public struct FamilyWeight
    {
        public ScentFamily Family;
        [Min(0f)] public float Weight;
    }

    public FamilyWeight[] Weights;

    public ScentProfile ToDomain()
    {
        var weights = new List<KeyValuePair<ScentFamily, float>>();

        if (Weights != null)
        {
            foreach (FamilyWeight weight in Weights)
            {
                if (!float.IsFinite(weight.Weight) || weight.Weight <= 0f) continue;
                weights.Add(new KeyValuePair<ScentFamily, float>(weight.Family, weight.Weight));
            }
        }

        return new ScentProfile(weights);
    }

    void OnValidate()
    {
        if (Weights == null) return;
        var seen = new HashSet<ScentFamily>();
        bool hasValid = false;
        for (int i = 0; i < Weights.Length; i++)
        {
            FamilyWeight weight = Weights[i];
            if (!float.IsFinite(weight.Weight) || weight.Weight < 0f)
                Debug.LogWarning($"{name}: invalid weight for {weight.Family}.", this);
            if (weight.Weight > 0f && float.IsFinite(weight.Weight))
                hasValid = true;
            if (!seen.Add(weight.Family))
                Debug.LogWarning($"{name}: duplicate family {weight.Family}.", this);
        }

        if (!hasValid)
            Debug.LogWarning($"{name}: profile has no valid positive weights.", this);
    }
}

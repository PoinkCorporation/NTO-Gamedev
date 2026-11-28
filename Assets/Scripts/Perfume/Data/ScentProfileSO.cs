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
                weights.Add(new KeyValuePair<ScentFamily, float>(weight.Family, weight.Weight));
        }

        return new ScentProfile(weights);
    }
}

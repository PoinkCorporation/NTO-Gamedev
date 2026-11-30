using UnityEngine;

[CreateAssetMenu(fileName = "GameRules", menuName = "Scriptable Objects/GameRulesSO")]
public class GameRulesSO : ScriptableObject
{
    [Min(0)] public int VictoryMoneyThreshold;

    void OnValidate()
    {
        if (VictoryMoneyThreshold < 0)
        {
            Debug.LogWarning($"{name}: VictoryMoneyThreshold cannot be negative.", this);
            VictoryMoneyThreshold = 0;
        }
    }
}

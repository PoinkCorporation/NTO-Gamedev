using UnityEngine;

[CreateAssetMenu(fileName = "DialogueAudioInfo", menuName = "Scriptable Objects/DialogueAudioInfoSO")]
public class DialogueAudioInfoSO : ScriptableObject
{
    public string ID;
    public  AudioClip[] DialogueTypingSoundClips;
    [Range(1, 5)] public int FrequencyLevel = 2;
    [Range(-3, 3)] public float MinPitch = 0.5f;
    [Range(-3, 3)] public float MaxPitch = 3f;
    public bool StopAudioSource;
}

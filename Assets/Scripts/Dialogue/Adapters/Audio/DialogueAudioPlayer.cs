using System.Collections.Generic;
using UnityEngine;

public sealed class DialogueAudioPlayer : MonoBehaviour
{
    [SerializeField] DialogueAudioInfoSO defaultAudioInfo;
    [SerializeField] DialogueAudioInfoSO[] audioInfos;
    [SerializeField] bool makePredictable;

    DialogueAudioInfoSO currentAudioInfo;
    Dictionary<string, DialogueAudioInfoSO> audioInfoDictionary;
    AudioSource audioSource;

    void Awake()
    {
        audioSource = GetComponent<AudioSource>();

        audioInfoDictionary = new Dictionary<string, DialogueAudioInfoSO>();
        audioInfoDictionary[defaultAudioInfo.ID] = defaultAudioInfo;
        foreach (DialogueAudioInfoSO audioInfo in audioInfos)
            audioInfoDictionary[audioInfo.ID] = audioInfo;

        currentAudioInfo = defaultAudioInfo;
    }

    public void SetAudioInfo(string id)
    {
        if (audioInfoDictionary.TryGetValue(id, out DialogueAudioInfoSO info))
            currentAudioInfo = info;
        else
            Debug.LogWarning($"Failed to find audio info for id: {id}");
    }

    public void OnCharacterTyped(int characterCount, char character)
    {
        if (currentAudioInfo == null) return;

        AudioClip[] clips = currentAudioInfo.DialogueTypingSoundClips;
        if (clips == null || clips.Length == 0) return;

        if (characterCount % currentAudioInfo.FrequencyLevel != 0) return;

        if (currentAudioInfo.StopAudioSource)
            audioSource.Stop();

        AudioClip clip;
        if (makePredictable)
        {
            int hash = Mathf.Abs(character.GetHashCode());
            clip = clips[hash % clips.Length];

            int minPitch = (int)(currentAudioInfo.MinPitch * 100);
            int maxPitch = (int)(currentAudioInfo.MaxPitch * 100);
            int range = maxPitch - minPitch;
            audioSource.pitch = range != 0
                ? ((hash % range) + minPitch) / 100f
                : currentAudioInfo.MinPitch;
        }
        else
        {
            clip = clips[Random.Range(0, clips.Length)];
            audioSource.pitch = Random.Range(currentAudioInfo.MinPitch, currentAudioInfo.MaxPitch);
        }

        audioSource.PlayOneShot(clip);
    }

    public void Stop() => audioSource.Stop();
}
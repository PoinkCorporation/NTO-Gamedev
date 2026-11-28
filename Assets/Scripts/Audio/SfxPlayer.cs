using UnityEngine;

public sealed class SfxPlayer : MonoBehaviour
{
    [SerializeField] AudioSource source;

    [Header("Gameplay")]
    [SerializeField] AudioClip[] pourClips;
    [SerializeField] AudioClip[] removeClips;
    [SerializeField] AudioClip[] moneyClips;

    public void PlayOne(AudioClip clip, float volume = 1f, float pitch = 1f)
    {
        if (clip == null || source == null) return;
        source.pitch = pitch;
        source.PlayOneShot(clip, volume);
        source.pitch = 1f;
    }

    public void PlayRandom(AudioClip[] clips, float volume = 1f, float pitchVariance = 0f)
    {
        if (clips == null || clips.Length == 0) return;
        AudioClip clip = clips[UnityEngine.Random.Range(0, clips.Length)];
        float pitch = pitchVariance > 0f ? UnityEngine.Random.Range(1f - pitchVariance, 1f + pitchVariance) : 1f;
        PlayOne(clip, volume, pitch);
    }

    public void PlayPour() => PlayRandom(pourClips, 0.5f, 0.03f);
    public void PlayRemove() => PlayRandom(removeClips);
    public void PlayMoney() => PlayRandom(moneyClips, 0.7f);
}

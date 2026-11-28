using UnityEngine;

public sealed class MusicPlayer : MonoBehaviour
{
    [SerializeField] AudioSource source;
    [SerializeField] AudioClip defaultClip;
    [SerializeField] bool playOnAwake = true;

    void Awake()
    {
        if (source == null) source = GetComponent<AudioSource>();
        source.loop = true;
        source.playOnAwake = false;
    }

    void Start()
    {
        if (playOnAwake && defaultClip != null)
            Play(defaultClip);
    }

    public void Play(AudioClip clip, bool restart = false)
    {
        if (clip == null) return;
        if (source.clip == clip && source.isPlaying && !restart) return;
        source.clip = clip;
        source.Play();
    }
}

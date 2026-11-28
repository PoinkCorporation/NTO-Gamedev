using UnityEngine;
using UnityEngine.Audio;

public static class GameSettings
{
    const string MasterVolumeKey = "settings.master_volume";
    const string MusicVolumeKey = "settings.music_volume";
    const string SfxVolumeKey = "settings.sfx_volume";
    const string FullscreenKey = "settings.fullscreen";

    const string MasterVolumeParam = "MasterVolume";
    const string MusicVolumeParam = "MusicVolume";
    const string SfxVolumeParam = "SfxVolume";

    public static float MasterVolume { get; private set; } = 1f;
    public static float MusicVolume { get; private set; } = 1f;
    public static float SfxVolume { get; private set; } = 1f;
    public static bool Fullscreen { get; private set; } = true;

    static AudioMixer audioMixer;
    static bool loaded;

    public static void Initialize(AudioMixer mixer)
    {
        audioMixer = mixer;
        if (loaded)
            ApplyAll();
    }

    public static void Load()
    {
        MasterVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(MasterVolumeKey, 1f));
        MusicVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(MusicVolumeKey, 1f));
        SfxVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(SfxVolumeKey, 1f));
        Fullscreen = PlayerPrefs.GetInt(FullscreenKey, Screen.fullScreen ? 1 : 0) == 1;
        loaded = true;
    }

    public static void ApplyAll()
    {
        ApplyVolume(MasterVolumeParam, MasterVolume);
        ApplyVolume(MusicVolumeParam, MusicVolume);
        ApplyVolume(SfxVolumeParam, SfxVolume);
        ApplyFullscreen(Fullscreen);
    }

    public static void SetMasterVolume(float value)
    {
        MasterVolume = Mathf.Clamp01(value);
        ApplyVolume(MasterVolumeParam, MasterVolume);
        PlayerPrefs.SetFloat(MasterVolumeKey, MasterVolume);
    }

    public static void SetMusicVolume(float value)
    {
        MusicVolume = Mathf.Clamp01(value);
        ApplyVolume(MusicVolumeParam, MusicVolume);
        PlayerPrefs.SetFloat(MusicVolumeKey, MusicVolume);
    }

    public static void SetSfxVolume(float value)
    {
        SfxVolume = Mathf.Clamp01(value);
        ApplyVolume(SfxVolumeParam, SfxVolume);
        PlayerPrefs.SetFloat(SfxVolumeKey, SfxVolume);
    }

    public static void SetFullscreen(bool enabled)
    {
        Fullscreen = enabled;
        ApplyFullscreen(Fullscreen);
        PlayerPrefs.SetInt(FullscreenKey, Fullscreen ? 1 : 0);
    }

    public static void Save()
    {
        PlayerPrefs.Save();
    }

    static void ApplyVolume(string parameter, float value)
    {
        if (audioMixer == null)
            return;

        float db = value <= 0.0001f ? -80f : Mathf.Log10(value) * 20f;
        audioMixer.SetFloat(parameter, db);
    }

    static void ApplyFullscreen(bool enabled)
    {
        Screen.fullScreenMode = enabled ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed;
        Screen.fullScreen = enabled;
    }
}

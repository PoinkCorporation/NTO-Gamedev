using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public sealed class InGameSettingsController : MonoBehaviour
{
    [Header("Audio")]
    [SerializeField] AudioMixer audioMixer;

    [Header("UI")]
    [SerializeField] GameObject settingsPanel;
    [SerializeField] Button openButton;
    [SerializeField] Button backButton;
    [SerializeField] Button mainMenuButton;

    [Header("Settings")]
    [SerializeField] Slider masterVolumeSlider;
    [SerializeField] Slider musicVolumeSlider;
    [SerializeField] Slider sfxVolumeSlider;
    [SerializeField] Toggle fullscreenToggle;

    [Header("Behaviour")]
    [SerializeField] bool pauseOnOpen = true;

    public bool IsOpen => settingsPanel != null && settingsPanel.activeSelf;

    void Awake()
    {
        GameSettings.Initialize(audioMixer);
        GameSettings.Load();
        GameSettings.ApplyAll();
        SyncSettingsUI();
        Close();
    }

    void OnEnable()
    {
        if (openButton != null)
            openButton.onClick.AddListener(Open);

        if (backButton != null)
            backButton.onClick.AddListener(Close);

        if (mainMenuButton != null)
            mainMenuButton.onClick.AddListener(OnMainMenuClicked);

        if (masterVolumeSlider != null)
            masterVolumeSlider.onValueChanged.AddListener(OnMasterVolumeChanged);

        if (musicVolumeSlider != null)
            musicVolumeSlider.onValueChanged.AddListener(OnMusicVolumeChanged);

        if (sfxVolumeSlider != null)
            sfxVolumeSlider.onValueChanged.AddListener(OnSfxVolumeChanged);

        if (fullscreenToggle != null)
            fullscreenToggle.onValueChanged.AddListener(OnFullscreenChanged);
    }

    void OnDisable()
    {
        if (openButton != null)
            openButton.onClick.RemoveListener(Open);

        if (backButton != null)
            backButton.onClick.RemoveListener(Close);

        if (mainMenuButton != null)
            mainMenuButton.onClick.RemoveListener(OnMainMenuClicked);

        if (masterVolumeSlider != null)
            masterVolumeSlider.onValueChanged.RemoveListener(OnMasterVolumeChanged);

        if (musicVolumeSlider != null)
            musicVolumeSlider.onValueChanged.RemoveListener(OnMusicVolumeChanged);

        if (sfxVolumeSlider != null)
            sfxVolumeSlider.onValueChanged.RemoveListener(OnSfxVolumeChanged);

        if (fullscreenToggle != null)
            fullscreenToggle.onValueChanged.RemoveListener(OnFullscreenChanged);

        GameSettings.Save();
        RestoreTimeScale();
    }

    public void Open()
    {
        if (settingsPanel != null)
            settingsPanel.SetActive(true);

        SyncSettingsUI();

        if (pauseOnOpen)
            Time.timeScale = 0f;
    }

    public void Close()
    {
        if (settingsPanel != null)
            settingsPanel.SetActive(false);

        GameSettings.Save();
        RestoreTimeScale();
    }

    public void Toggle()
    {
        if (IsOpen)
            Close();
        else
            Open();
    }

    void Update()
    {
        if (InputManager.PauseWasPressed)
            Toggle();
    }

    void SyncSettingsUI()
    {
        if (masterVolumeSlider != null)
            masterVolumeSlider.SetValueWithoutNotify(GameSettings.MasterVolume);

        if (musicVolumeSlider != null)
            musicVolumeSlider.SetValueWithoutNotify(GameSettings.MusicVolume);

        if (sfxVolumeSlider != null)
            sfxVolumeSlider.SetValueWithoutNotify(GameSettings.SfxVolume);

        if (fullscreenToggle != null)
            fullscreenToggle.SetIsOnWithoutNotify(GameSettings.Fullscreen);
    }

    void OnMainMenuClicked()
    {
        GameSettings.Save();
        RestoreTimeScale();
        SceneManager.LoadScene("MainMenu");
    }

    void RestoreTimeScale()
    {
        if (pauseOnOpen)
            Time.timeScale = 1f;
    }

    void OnMasterVolumeChanged(float value) => GameSettings.SetMasterVolume(value);
    void OnMusicVolumeChanged(float value) => GameSettings.SetMusicVolume(value);
    void OnSfxVolumeChanged(float value) => GameSettings.SetSfxVolume(value);
    void OnFullscreenChanged(bool enabled) => GameSettings.SetFullscreen(enabled);
}

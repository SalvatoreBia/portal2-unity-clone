using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro; 
using System.Collections.Generic;

/// <summary>
/// Central manager for the main menu system. 
/// Handles UI navigation between panels, level unlocking logic, persistent settings, and UI audio feedback.
/// </summary>
public class MenuManager : MonoBehaviour
{
    [Header("UI Panels")]
    /// <summary>
    /// The primary menu panel containing "Start", "Settings", etc.
    /// </summary>
    public GameObject mainMenuPanel;

    /// <summary>
    /// The panel containing audio and gameplay settings.
    /// </summary>
    public GameObject settingsPanel;

    /// <summary>
    /// The panel displaying game credits.
    /// </summary>
    public GameObject creditsPanel;

    /// <summary>
    /// The panel containing the level selection buttons.
    /// </summary>
    public GameObject levelsPanel;

    [Header("Audio Settings")]
    /// <summary>
    /// Slider overseeing the background music volume.
    /// </summary>
    public Slider musicSlider;

    /// <summary>
    /// Slider overseeing the sound effects volume.
    /// </summary>
    public Slider effectsSlider;

    /// <summary>
    /// Toggle to enable or disable in-game weapon sound effects.
    /// </summary>
    public Toggle weaponEffectsToggle;

    /// <summary>
    /// AudioSource playing the main menu background track.
    /// </summary>
    public AudioSource menuMusic;
    
    [Header("UI Sounds")]
    /// <summary>
    /// Audio clip played when hovering over menu elements.
    /// </summary>
    public AudioClip hoverSound;

    /// <summary>
    /// Audio clip played when clicking menu elements.
    /// </summary>
    public AudioClip clickSound;

    /// <summary>
    /// Internal AudioSource used specifically for localized UI sound effects.
    /// </summary>
    private AudioSource _uiAudioSource;

    [Header("Levels Configuration")]
    /// <summary>
    /// Configuration asset containing the list of levels, their scenes, and display names.
    /// </summary>
    [Tooltip("Configuration asset containing level order and data.")]
    public LevelConfiguration levelConfig;
    
    /// <summary>
    /// List of UI Buttons corresponding to the entries in the level configuration.
    /// </summary>
    [Tooltip("Buttons corresponding to the levels in LevelConfiguration, in order.")]
    public List<Button> levelButtons;

    /// <summary>
    /// Initializes the UI audio source on component wake.
    /// </summary>
    void Awake()
    {
        _uiAudioSource = gameObject.AddComponent<AudioSource>();
        _uiAudioSource.playOnAwake = false;
    }

    /// <summary>
    /// Subscribes to global button events for hover and click sounds.
    /// </summary>
    void OnEnable()
    {
        PortalButtonController.OnHoverSound += PlayHoverSound;
        PortalButtonController.OnClickSound += PlayClickSound;
    }

    /// <summary>
    /// Unsubscribes from global button events to prevent memory leaks or errors.
    /// </summary>
    void OnDisable()
    {
        PortalButtonController.OnHoverSound -= PlayHoverSound;
        PortalButtonController.OnClickSound -= PlayClickSound;
    }

    /// <summary>
    /// Sets initial UI state, level button availability, and audio settings on start.
    /// </summary>
    void Start()
    {
        ShowMainMenu();
        UpdateLevelButtons();
        SetupLevelButtons();
        InitializeAudioSettings();
    }

    /// <summary>
    /// Plays the hover sound effect with volume derived from persistent settings.
    /// </summary>
    private void PlayHoverSound()
    {
        if (hoverSound != null && _uiAudioSource != null)
        {
            float vol = PlayerPrefs.GetFloat("EffectsVolume", 1.0f);
            _uiAudioSource.PlayOneShot(hoverSound, vol);
        }
    }

    /// <summary>
    /// Plays the click sound effect using the local audio source.
    /// </summary>
    private void PlayClickSound()
    {
        if (clickSound != null && _uiAudioSource != null)
        {
            float vol = PlayerPrefs.GetFloat("EffectsVolume", 1.0f);
            _uiAudioSource.PlayOneShot(clickSound, vol);
        }
    }

    /// <summary>
    /// Slider overseeing the mouse sensitivity.
    /// </summary>
    public Slider sensitivitySlider;

    /// <summary>
    /// Sets up the music/effects/sensitivity sliders and toggles based on saved PlayerPrefs.
    /// Also attaches listeners to update these values in real-time.
    /// </summary>
    private void InitializeAudioSettings()
    {
        if (musicSlider != null)
        {
            float savedMusicVolume = PlayerPrefs.GetFloat("MusicVolume", 1.0f);
            musicSlider.value = savedMusicVolume;

            if (menuMusic != null) 
            {
                menuMusic.volume = savedMusicVolume;
                if (!menuMusic.isPlaying) menuMusic.Play();
            }

            musicSlider.onValueChanged.AddListener(value => {
                PlayerPrefs.SetFloat("MusicVolume", value);
                PlayerPrefs.Save();
                if (menuMusic != null) menuMusic.volume = value;
            });
        }

        if (effectsSlider != null)
        {
            float savedEffectsVolume = PlayerPrefs.GetFloat("EffectsVolume", 1.0f);
            effectsSlider.value = savedEffectsVolume;

            effectsSlider.onValueChanged.AddListener(value => {
                PlayerPrefs.SetFloat("EffectsVolume", value);
                PlayerPrefs.Save();
            });
        }

        if (weaponEffectsToggle != null)
        {
            int savedEffects = PlayerPrefs.GetInt("WeaponEffects", 1);
            weaponEffectsToggle.isOn = (savedEffects == 1);
            
            weaponEffectsToggle.onValueChanged.AddListener(isOn => {
                PlayerPrefs.SetInt("WeaponEffects", isOn ? 1 : 0);
                PlayerPrefs.Save();
            });
        }

        if (sensitivitySlider != null)
        {
            sensitivitySlider.minValue = 0.1f;
            sensitivitySlider.maxValue = 5.0f;

            float savedSensitivity = PlayerPrefs.GetFloat("MouseSensitivity", 9.0f);
            sensitivitySlider.value = savedSensitivity;

            sensitivitySlider.onValueChanged.AddListener(value => {
                PlayerPrefs.SetFloat("MouseSensitivity", value);
                PlayerPrefs.Save();
            });
        }
    }

    /// <summary>
    /// Navigates the UI to the main menu panel.
    /// </summary>
    public void ShowMainMenu()
    {
        DeactivateAllPanels();
        mainMenuPanel.SetActive(true);
    }

    /// <summary>
    /// Navigates the UI to the level selection panel and refreshes button states.
    /// </summary>
    public void ShowLevels()
    {
        DeactivateAllPanels();
        levelsPanel.SetActive(true);
        UpdateLevelButtons();
    }

    /// <summary>
    /// Navigates the UI to the settings panel.
    /// </summary>
    public void ShowSettings()
    {
        DeactivateAllPanels();
        settingsPanel.SetActive(true);
    }

    /// <summary>
    /// Navigates the UI to the credits panel.
    /// </summary>
    public void ShowCredits()
    {
        DeactivateAllPanels();
        creditsPanel.SetActive(true);
    }

    /// <summary>
    /// Helper method to disable all primary menu panels.
    /// </summary>
    private void DeactivateAllPanels()
    {
        if (mainMenuPanel) mainMenuPanel.SetActive(false);
        if (settingsPanel) settingsPanel.SetActive(false);
        if (creditsPanel) creditsPanel.SetActive(false);
        if (levelsPanel) levelsPanel.SetActive(false);
    }

    /// <summary>
    /// Loads a specific game scene by name.
    /// </summary>
    /// <param name="sceneName">The exact name of the scene to load.</param>
    public void StartGame(string sceneName)
    {
        SceneManager.LoadScene(sceneName);
    }

    /// <summary>
    /// Terminates the application.
    /// </summary>
    public void QuitGame()
    {
        Application.Quit();
    }

    /// <summary>
    /// Attempts to load the scene stored as "LastLevel" in PlayerPrefs, 
    /// falling back to the first configured level if none is found.
    /// </summary>
    public void StartLastLevel()
    {
        if (PlayerPrefs.HasKey("LastLevel"))
        {
            SceneManager.LoadScene(PlayerPrefs.GetString("LastLevel"));
        }
        else
        {
            if (levelConfig != null && levelConfig.levels.Count > 0)
                SceneManager.LoadScene(levelConfig.levels[0].levelName);
            else
                SceneManager.LoadScene("Livello_1");
        }
    }

    /// <summary>
    /// Determines if a level should be accessible based on the unlock progression.
    /// </summary>
    /// <param name="levelName">The internal name of the level to check.</param>
    /// <returns>True if the level is unlocked or is the first level; otherwise false.</returns>
    public bool isLevelUnlocked(string levelName)
    {
        if (levelConfig != null && levelConfig.levels.Count > 0)
        {
             if (levelName == levelConfig.levels[0].levelName) return true;
        }
        else
        {
            if (levelName == "Livello_1") return true;
        }

        if (PlayerPrefs.HasKey(levelName))
        {
            return PlayerPrefs.GetInt(levelName) == 1;
        }
        else
        {
            return false;
        }
    }

    /// <summary>
    /// Forces all configured levels to an unlocked state in PlayerPrefs and refreshes the UI.
    /// </summary>
    public void UnlockAllLevels()
    {
        if (levelConfig != null && levelConfig.levels != null)
        {
            foreach (var lvl in levelConfig.levels)
            {
                PlayerPrefs.SetInt(lvl.levelName, 1);
            }
        }
        PlayerPrefs.Save();
        UpdateLevelButtons();
    }

    /// <summary>
    /// Wipes all persistent progress data but keeps the first level unlocked.
    /// </summary>
    public void ResetProgress()
    {
        PlayerPrefs.DeleteAll();
        if (levelConfig != null && levelConfig.levels.Count > 0)
        {
             PlayerPrefs.SetInt(levelConfig.levels[0].levelName, 1);
        }
        else
        {
             PlayerPrefs.SetInt("Livello_1", 1);
        }
        PlayerPrefs.Save();
        UpdateLevelButtons();
    }

    /// <summary>
    /// Updates the interactable property of level buttons based on the user's unlock progress.
    /// </summary>
    private void UpdateLevelButtons()
    {
        if (levelConfig == null || levelButtons == null) return;

        for (int i = 0; i < levelButtons.Count; i++)
        {
            if (i < levelConfig.levels.Count)
            {
                var btn = levelButtons[i];
                var lvlData = levelConfig.levels[i];
                
                if (btn != null)
                {
                    bool unlocked = isLevelUnlocked(lvlData.levelName);
                    btn.interactable = unlocked;
                }
            }
        }
    }

    /// <summary>
    /// Binds level data (display names and scene names) to the UI buttons.
    /// </summary>
    private void SetupLevelButtons()
    {
         if (levelConfig == null || levelButtons == null) return;

        for (int i = 0; i < levelButtons.Count; i++)
        {
            if (i < levelConfig.levels.Count)
            {
                var btn = levelButtons[i];
                var lvlData = levelConfig.levels[i];

                if (btn != null)
                {
                    if (!string.IsNullOrEmpty(lvlData.displayName))
                    {
                        TMP_Text btnText = btn.GetComponentInChildren<TMP_Text>();
                        if (btnText != null)
                        {
                            btnText.text = lvlData.displayName;
                        }
                    }

                    string sceneName = lvlData.levelName;
                    btn.onClick.RemoveAllListeners();
                    btn.onClick.AddListener(() => StartGame(sceneName));
                }
            }
        }
    }
}

using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro; 
using System.Collections.Generic;

/// <summary>
/// Manages the main menu UI, level selection, and settings.
/// </summary>
public class MenuManager : MonoBehaviour
{
    [Header("UI Panels")]
    public GameObject mainMenuPanel;
    public GameObject settingsPanel;
    public GameObject creditsPanel;
    public GameObject levelsPanel;

    [Header("Audio Settings")]
    public Slider musicSlider;
    public Slider effectsSlider;
    public Toggle weaponEffectsToggle;
    public AudioSource menuMusic;
    
    [Header("UI Sounds")]
    public AudioClip hoverSound;
    public AudioClip clickSound;
    private AudioSource _uiAudioSource;

    [Header("Levels Configuration")]
    [Tooltip("Configuration asset containing level order and data.")]
    public LevelConfiguration levelConfig;
    
    [Tooltip("Buttons corresponding to the levels in LevelConfiguration, in order.")]
    public List<Button> levelButtons;

    void Awake()
    {
        _uiAudioSource = gameObject.AddComponent<AudioSource>();
        _uiAudioSource.playOnAwake = false;
    }

    void OnEnable()
    {
        PortalButtonController.OnHoverSound += PlayHoverSound;
        PortalButtonController.OnClickSound += PlayClickSound;
    }

    void OnDisable()
    {
        PortalButtonController.OnHoverSound -= PlayHoverSound;
        PortalButtonController.OnClickSound -= PlayClickSound;
    }

    void Start()
    {
        ShowMainMenu();
        UpdateLevelButtons();
        SetupLevelButtons();

        InitializeAudioSettings();
    }

    private void PlayHoverSound()
    {
        if (hoverSound != null && _uiAudioSource != null)
        {
            float vol = PlayerPrefs.GetFloat("EffectsVolume", 1.0f);
            _uiAudioSource.PlayOneShot(hoverSound, vol);
        }
    }

    private void PlayClickSound()
    {
        if (clickSound != null)
        {
            float vol = PlayerPrefs.GetFloat("EffectsVolume", 1.0f);
            AudioUtils.PlaySoundPersistent(clickSound, vol);
        }
    }

    private void InitializeAudioSettings()
    {
        // Music Slider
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

        // Effects Slider
        if (effectsSlider != null)
        {
            float savedEffectsVolume = PlayerPrefs.GetFloat("EffectsVolume", 1.0f);
            effectsSlider.value = savedEffectsVolume;

            effectsSlider.onValueChanged.AddListener(value => {
                PlayerPrefs.SetFloat("EffectsVolume", value);
                PlayerPrefs.Save();
            });
        }

        // Weapon Effects Toggle
        if (weaponEffectsToggle != null)
        {
            int savedEffects = PlayerPrefs.GetInt("WeaponEffects", 1);
            weaponEffectsToggle.isOn = (savedEffects == 1);
            
            weaponEffectsToggle.onValueChanged.AddListener(isOn => {
                PlayerPrefs.SetInt("WeaponEffects", isOn ? 1 : 0);
                PlayerPrefs.Save();
            });
        }
    }

    public void ShowMainMenu()
    {
        DeactivateAllPanels();
        mainMenuPanel.SetActive(true);
    }

    public void ShowLevels()
    {
        DeactivateAllPanels();
        levelsPanel.SetActive(true);
        UpdateLevelButtons();
    }

    public void ShowSettings()
    {
        DeactivateAllPanels();
        settingsPanel.SetActive(true);
    }

    public void ShowCredits()
    {
        DeactivateAllPanels();
        creditsPanel.SetActive(true);
    }

    private void DeactivateAllPanels()
    {
        if (mainMenuPanel) mainMenuPanel.SetActive(false);
        if (settingsPanel) settingsPanel.SetActive(false);
        if (creditsPanel) creditsPanel.SetActive(false);
        if (levelsPanel) levelsPanel.SetActive(false);
    }

    public void StartGame(string sceneName)
    {
        SceneManager.LoadScene(sceneName);
    }

    public void QuitGame()
    {
        Application.Quit();
    }

    public void StartLastLevel()
    {
        if (PlayerPrefs.HasKey("LastLevel"))
        {
            SceneManager.LoadScene(PlayerPrefs.GetString("LastLevel"));
        }
        else
        {
            // Fallback: try first level in config, else default string
            if (levelConfig != null && levelConfig.levels.Count > 0)
                SceneManager.LoadScene(levelConfig.levels[0].levelName);
            else
                SceneManager.LoadScene("Livello_1");
        }
    }

    /// <summary>
    /// Checks if a level is unlocked based on PlayerPrefs.
    /// Level 1 is always unlocked (assumed to be the first one in list).
    /// </summary>
    public bool isLevelUnlocked(string levelName)
    {
        if (levelConfig != null && levelConfig.levels.Count > 0)
        {
             // Assume first level is always unlocked
             if (levelName == levelConfig.levels[0].levelName) return true;
        }
        else
        {
            // Fallback if no config, though ideally should not happen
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
    /// Unlocks all levels configured in the list.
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
    /// Resets all progress but ensures Level 1 remains unlocked.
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
    /// Updates the interactable state of level buttons based on unlock status.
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
    /// Automatically assigns OnClick listeners and Display Name text to level buttons.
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
                    // Set Button Text if provided
                    if (!string.IsNullOrEmpty(lvlData.displayName))
                    {
                        TMP_Text btnText = btn.GetComponentInChildren<TMP_Text>();
                        if (btnText != null)
                        {
                            btnText.text = lvlData.displayName;
                        }
                    }

                    // Add Load Scene Listener
                    string sceneName = lvlData.levelName;
                    btn.onClick.RemoveAllListeners();
                    btn.onClick.AddListener(() => StartGame(sceneName));
                }
            }
        }
    }
}

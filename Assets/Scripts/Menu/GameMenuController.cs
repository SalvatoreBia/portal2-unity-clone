using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

/// <summary>
/// Controller for the in-game menus, including pause, death, level completion, and loading screens.
/// Manages UI state, transitions, and associated audio effects.
/// </summary>
public class GameMenuController : MonoBehaviour
{
    [Header("UI Sounds")]
    [Tooltip("Sound played when hovering over a button.")]
    [SerializeField] private AudioClip hoverSound;
    [Tooltip("Sound played when clicking a button.")]
    [SerializeField] private AudioClip clickSound;

    private AudioSource _uiAudioSource;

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
        if (clickSound != null && _uiAudioSource != null)
        {
            float vol = PlayerPrefs.GetFloat("EffectsVolume", 1.0f);
            _uiAudioSource.PlayOneShot(clickSound, vol);
        }
    }

    [Header("Panels")]
    [Tooltip("Panel displayed during loading sequences.")]
    [SerializeField] private GameObject loadingPanel;
    [Tooltip("Main Container for the Pause Menu (includes Principal and Settings).")]
    [SerializeField] private GameObject pauseMenuContainer;
    [Tooltip("The main buttons panel within the Pause Menu.")]
    [SerializeField] private GameObject principalPausePanel;
    [Tooltip("Heads-Up Display panel containing crosshairs and other gameplay info.")]
    [SerializeField] private GameObject hudPanel;
    [Tooltip("Panel displayed upon player death.")]
    [SerializeField] private GameObject deathPanel;
    [Tooltip("Panel displayed upon level completion.")]
    [SerializeField] private GameObject completePanel;
    [Tooltip("Panel displayed for in-game settings.")]
    [SerializeField] private GameObject settingsPanel;
    [Tooltip("Panel containing the tooltip.")]
    [SerializeField] private GameObject tooltipPanel;

    [Header("Settings UI")]
    [Tooltip("Slider for adjusting mouse sensitivity in-game.")]
    [SerializeField] private Slider sensitivitySlider;
    [Tooltip("Slider for adjusting music volume.")]
    [SerializeField] private Slider musicSlider;
    [Tooltip("Slider for adjusting sound effects volume.")]
    [SerializeField] private Slider effectsSlider;
    [Tooltip("Toggle for enabling/disabling weapon effects.")]
    [SerializeField] private Toggle weaponEffectsToggle;

    [Header("Audio")]
    [Tooltip("Music played upon level completion.")]
    [SerializeField] private AudioClip victoryMusic;

    [Header("Pointers")]
    [Tooltip("Sprites for the crosshair (inactive and active).")]
    [SerializeField] private Sprite[] crosshairSprites;
    [Tooltip("Sprites representing the state of placed portals.")]
    [SerializeField] private Sprite[] portalPointerSprites;

    [Tooltip("Image component for the center crosshair.")]
    [SerializeField] private Image crosshairImage;
    [Tooltip("Image component for the portal indicator.")]
    [SerializeField] private Image portalPointerImage;



    [Tooltip("Text component for the tooltip.")]
    [SerializeField] private TMPro.TMP_Text tooltipText;

    [Header("Loading Components")]
    [Tooltip("Component for the loading duck animation.")]
    [SerializeField] private LoadingDuck loadingDuck;

    [Tooltip("Text component for the loading title.")]
    [SerializeField] private TMPro.TMP_Text loadingTitleText;

    [Tooltip("Sound played upon player death.")]
    [SerializeField] private AudioClip deathSound;

    private void StartLoading(float duration, string title)
    {
        SetLoadingPanel(true);
        SetPausePanel(false);
        SetHUDPanel(false);
        SetDeathPanel(false);
        SetTooltipPanel(false);

        if (loadingDuck != null)
        {
            loadingDuck.Play(duration);
        }

        if (loadingTitleText != null)
        {
             loadingTitleText.text = !string.IsNullOrEmpty(title) ? title : "Loading...";
        }

        Invoke("OnLoadingFinished", duration);
    }

    private void OnLoadingFinished()
    {
        StartGame();
    }

    private void SetLoadingPanel(bool active)
    {
        if (loadingPanel != null) loadingPanel.SetActive(active);
    }

    private bool IsLoading => loadingPanel != null && loadingPanel.activeSelf;

    private bool IsDeathPanelActive => deathPanel != null && deathPanel.activeSelf;

    private void SetPausePanel(bool active)
    {
        if (pauseMenuContainer != null) pauseMenuContainer.SetActive(active);
    }

    private void SetHUDPanel(bool active)
    {
        if (hudPanel != null) hudPanel.SetActive(active);
        if (!active) SetTooltipPanel(false);
    }

    private void SetTooltipPanel(bool active)
    {
        if (tooltipPanel != null) tooltipPanel.SetActive(active);
    }

    private void SetDeathPanel(bool active)
    {
        if (deathPanel != null) deathPanel.SetActive(active);
    }

    private void SetCompletePanel(bool active)
    {
        if (completePanel != null) completePanel.SetActive(active);
    }

    private bool IsCompletePanelActive => completePanel != null && completePanel.activeSelf;

    [Header("Game State")]
    [SerializeField] private float loadingDuration = 0.8f;
    private bool isPaused = false;
    private bool isOrangePortalPlaced = false;
    private bool isBluePortalPlaced = false;

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (IsLoading || IsDeathPanelActive || IsCompletePanelActive) return ;
            
            if (isPaused) 
            {
                Unpause();
            }
            else 
            {
                Pause();
            }
        }

        if (isPaused)
        {
            if (IsSettingsPanelActive) return;

            if (Input.GetKeyDown(KeyCode.R))
            {
                RestartLevel();
            }
            else if (Input.GetKeyDown(KeyCode.M))
            {
                LoadMainMenu();
            }
            else if (Input.GetKeyDown(KeyCode.S))
            {
                OpenSettings();
            }
        }
        else if (IsDeathPanelActive)
        {
            if (Input.GetKeyDown(KeyCode.R))
            {
                RestartLevel();
            }
            else if (Input.GetKeyDown(KeyCode.M))
            {
                LoadMainMenu();
            }
        }
        else if (IsCompletePanelActive)
        {
            if (Input.GetKeyDown(KeyCode.N))
            {
                LoadNextLevel();
            }
            else if (Input.GetKeyDown(KeyCode.M))
            {
                LoadMainMenu();
            }
        }
    }

    private bool IsSettingsPanelActive => settingsPanel != null && settingsPanel.activeSelf;

    private void ShowSettings(bool show)
    {
        if (settingsPanel == null) return;

        settingsPanel.SetActive(show);
        if (principalPausePanel != null) principalPausePanel.SetActive(!show);

        if (show)
        {
            InitializeSettings();
        }
    }

    public void OpenSettings()
    {
        ShowSettings(true);
    }

    public void CloseSettings()
    {
        ShowSettings(false);
    }

    private void InitializeSettings()
    {
        // Sensitivity
        if (sensitivitySlider != null)
        {
            sensitivitySlider.minValue = 0.1f;
            sensitivitySlider.maxValue = 5.0f;

            float savedSensitivity = PlayerPrefs.GetFloat("MouseSensitivity", 9.0f);
            sensitivitySlider.value = savedSensitivity;

            sensitivitySlider.onValueChanged.RemoveAllListeners();
            sensitivitySlider.onValueChanged.AddListener(UpdateSensitivity);
        }

        // Music Volume
        if (musicSlider != null)
        {
            float savedMusic = PlayerPrefs.GetFloat("MusicVolume", 1.0f);
            musicSlider.value = savedMusic;

            musicSlider.onValueChanged.RemoveAllListeners();
            musicSlider.onValueChanged.AddListener(UpdateMusicVolume);
        }

        // Effects Volume
        if (effectsSlider != null)
        {
            float savedEffects = PlayerPrefs.GetFloat("EffectsVolume", 1.0f);
            effectsSlider.value = savedEffects;

            effectsSlider.onValueChanged.RemoveAllListeners();
            effectsSlider.onValueChanged.AddListener(UpdateEffectsVolume);
        }

        // Weapon Effects Toggle
        if (weaponEffectsToggle != null)
        {
            int savedWeaponEffects = PlayerPrefs.GetInt("WeaponEffects", 1);
            weaponEffectsToggle.isOn = (savedWeaponEffects == 1);

            weaponEffectsToggle.onValueChanged.RemoveAllListeners();
            weaponEffectsToggle.onValueChanged.AddListener(UpdateWeaponEffects);
        }
    }

    private void UpdateSensitivity(float value)
    {
        PlayerPrefs.SetFloat("MouseSensitivity", value);
        PlayerPrefs.Save();

        MouseLook[] mouseLooks = FindObjectsByType<MouseLook>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (var ml in mouseLooks)
        {
            ml.UpdateSensitivity(value);
        }
    }

    private void UpdateMusicVolume(float value)
    {
        PlayerPrefs.SetFloat("MusicVolume", value);
        PlayerPrefs.Save();
        
        // Update current music if playing (victory music is handled by _uiAudioSource)
        if (_uiAudioSource != null && _uiAudioSource.clip == victoryMusic && _uiAudioSource.isPlaying)
        {
            _uiAudioSource.volume = value;
        }
    }

    private void UpdateEffectsVolume(float value)
    {
        PlayerPrefs.SetFloat("EffectsVolume", value);
        PlayerPrefs.Save();
    }

    private void UpdateWeaponEffects(bool value)
    {
        PlayerPrefs.SetInt("WeaponEffects", value ? 1 : 0);
        PlayerPrefs.Save();
    }

    public void StartupSequence(string levelDisplayName = null)
    {
        Time.timeScale = 1f;

        string title = !string.IsNullOrEmpty(levelDisplayName) ? levelDisplayName : SceneManager.GetActiveScene().name;
        StartLoading(loadingDuration, title);

        ToggleGameplayScripts(false);
        
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    public void StartGame()
    {
        SetLoadingPanel(false);
        SetHUDPanel(true);

        ToggleGameplayScripts(true);

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        LoadGUI();
        
        Time.timeScale = 1f;
    }

    public void Pause()
    {
        isPaused = true;
        
        if (Managers.Sound != null) Managers.Sound.PauseAllSounds();

        SetPausePanel(true);
        if (principalPausePanel != null) principalPausePanel.SetActive(true);
        if (settingsPanel != null) settingsPanel.SetActive(false);

        SetHUDPanel(false);

        Time.timeScale = 0f;

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        ToggleGameplayScripts(false);
    }

    public void Unpause()
    {
        isPaused = false;

        if (Managers.Sound != null) Managers.Sound.UnpauseAllSounds();

        SetPausePanel(false); // Should hide container
        SetHUDPanel(true);

        Time.timeScale = 1f;

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        ToggleGameplayScripts(true);
    }

    public void ShowGameOver()
    {
        SetDeathPanel(true);
        SetHUDPanel(false);

        if (Managers.Sound != null) Managers.Sound.PauseAllSounds();

        Time.timeScale = 0f;

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        ToggleGameplayScripts(false);

        if (deathSound != null && _uiAudioSource != null)
        {
            float vol = PlayerPrefs.GetFloat("EffectsVolume", 1.0f);
            _uiAudioSource.PlayOneShot(deathSound, vol);
        }
    }

    private string _nextLevelName;

    public void ShowCompletePanel(string nextLevelName = null)
    {
        _nextLevelName = nextLevelName;
        SetCompletePanel(true);
        SetHUDPanel(false);

        if (Managers.Sound != null) Managers.Sound.PauseAllSounds();

        Time.timeScale = 0f;

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        ToggleGameplayScripts(false);

        if (victoryMusic != null && _uiAudioSource != null)
        {
            float musicVol = PlayerPrefs.GetFloat("MusicVolume", 1.0f);
            
            _uiAudioSource.clip = victoryMusic;
            _uiAudioSource.volume = musicVol;
            _uiAudioSource.loop = true;
            _uiAudioSource.Play();
        }
    }
    public void ReturnPauseMenu()
    {
        CloseSettings();
    }

    public void RestartLevel()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    public void QuitGame()
    {
        Application.Quit();
    }

    public void LoadMainMenu()
    {
        SceneManager.LoadScene("MainMenu");
    }

    public void LoadNextLevel()
    {
        if (!string.IsNullOrEmpty(_nextLevelName))
        {
            SceneManager.LoadScene(_nextLevelName);
        }
        else
        {
            int nextSceneIndex = SceneManager.GetActiveScene().buildIndex + 1;
            if (nextSceneIndex < SceneManager.sceneCountInBuildSettings)
            {
                SceneManager.LoadScene(nextSceneIndex);
            }
            else
            {
                Debug.Log("Last level reached.");
            }
        }
    }

    private void ToggleGameplayScripts(bool enable)
    {
        MouseLook[] mouseLooks = FindObjectsByType<MouseLook>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (var ml in mouseLooks) ml.enabled = enable;

        FPSInput[] inputs = FindObjectsByType<FPSInput>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (var inp in inputs) inp.enabled = enable;

        PortalShooting[] shooters = FindObjectsByType<PortalShooting>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (var ps in shooters) ps.enabled = enable;
    }

    private void LoadGUI()
    {
        SetHUDPanel(true);

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        ReloadPortalPointer();
    }

    public void PlaceOrangePortal()
    {
        isOrangePortalPlaced = true;
        ReloadPortalPointer();
    }

    public void PlaceBluePortal()
    {
        isBluePortalPlaced = true;
        ReloadPortalPointer();
    }

    public void UnplaceOrangePortal()
    {
        isOrangePortalPlaced = false;
        ReloadPortalPointer();
    }

    public void UnplaceBluePortal()
    {
        isBluePortalPlaced = false;
        ReloadPortalPointer();
    }

    private void ReloadPortalPointer()
    {
        UpdatePortalIcons(isBluePortalPlaced, isOrangePortalPlaced);
    }

    public void SetCrosshairIcon(bool active)
    {
        if (crosshairImage != null && crosshairSprites.Length >= 2)
        {
            crosshairImage.sprite = active ? crosshairSprites[1] : crosshairSprites[0];
        }
    }

    private void UpdatePortalIcons(bool bluePlaced, bool orangePlaced)
    {
        if (portalPointerImage == null || portalPointerSprites == null || portalPointerSprites.Length < 4) return;

        int index = (bluePlaced, orangePlaced) switch
        {
            (false, false) => 0,
            (true, false) => 1,
            (false, true) => 2,
            (true, true) => 3
        };

        portalPointerImage.sprite = portalPointerSprites[index];
    }

    public void ShowTooltip(string text)
    {
        // Don't show tooltip if HUD is inactive
        if (hudPanel != null && !hudPanel.activeSelf) return;

        if (tooltipText != null) tooltipText.text = text;
        if (tooltipPanel != null) tooltipPanel.SetActive(true);
    }

    public void HideTooltip()
    {
        if (tooltipPanel != null) tooltipPanel.SetActive(false);
    }
}

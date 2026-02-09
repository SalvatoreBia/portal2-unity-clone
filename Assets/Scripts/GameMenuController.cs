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

    /// <summary> Audio source for UI sound effects. </summary>
    private AudioSource _uiAudioSource;

    /// <summary>
    /// Initializes the UI audio source.
    /// </summary>
    void Awake()
    {
        _uiAudioSource = gameObject.AddComponent<AudioSource>();
        _uiAudioSource.playOnAwake = false;
    }

    /// <summary>
    /// Subscribes to button hover and click events.
    /// </summary>
    void OnEnable()
    {
        PortalButtonController.OnHoverSound += PlayHoverSound;
        PortalButtonController.OnClickSound += PlayClickSound;
    }

    /// <summary>
    /// Unsubscribes from button hover and click events to prevent memory leaks.
    /// </summary>
    void OnDisable()
    {
        PortalButtonController.OnHoverSound -= PlayHoverSound;
        PortalButtonController.OnClickSound -= PlayClickSound;
    }

    /// <summary>
    /// Plays the hover sound effect.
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
    /// Plays the click sound effect using a persistent audio object.
    /// </summary>
    private void PlayClickSound()
    {
        if (clickSound != null)
        {
            float vol = PlayerPrefs.GetFloat("EffectsVolume", 1.0f);
            AudioUtils.PlaySoundPersistent(clickSound, vol);
        }
    }

    [Header("Panels")]
    [Tooltip("Panel displayed during loading sequences.")]
    [SerializeField] private GameObject loadingPanel;
    [Tooltip("Panel displayed when the game is paused.")]
    [SerializeField] private GameObject pausePanel;
    [Tooltip("Heads-Up Display panel containing crosshairs and other gameplay info.")]
    [SerializeField] private GameObject hudPanel;
    [Tooltip("Panel displayed upon player death.")]
    [SerializeField] private GameObject deathPanel;
    [Tooltip("Panel displayed upon level completion.")]
    [SerializeField] private GameObject completePanel;

    [Header("Audio")]
    [Tooltip("Music played upon level completion.")]
    [SerializeField] private AudioClip victoryMusic;

    [Header("Pointers")]
    [Tooltip("Sprites for the crosshair (inactive and active).")]
    [SerializeField] private Sprite[] crosshairSprites;
    [Tooltip("Sprites representing the state of placed portals.")]
    [SerializeField] private Sprite[] portalPointerSprites;

    /// <summary> Image component for the center crosshair icon. </summary>
    [Tooltip("Image component for the center crosshair.")]
    [SerializeField] private Image crosshairImage;
    /// <summary> Image component for the portal status indicator. </summary>
    [Tooltip("Image component for the portal indicator.")]
    [SerializeField] private Image portalPointerImage;

    [Header("Loading Components")]
    /// <summary> Component responsible for the animated loading duck. </summary>
    [Tooltip("Component for the loading duck animation.")]
    [SerializeField] private LoadingDuck loadingDuck;

    /// <summary> Text component displaying the title on the loading screen. </summary>
    [Tooltip("Text component for the loading title.")]
    [SerializeField] private TMPro.TMP_Text loadingTitleText;

    /// <summary> Sound effect played when the player dies. </summary>
    [Tooltip("Sound played upon player death.")]
    [SerializeField] private AudioClip deathSound;

    /// <summary>
    /// Starts the loading sequence with a specified duration and title.
    /// </summary>
    /// <param name="duration">Duration of the loading screen.</param>
    /// <param name="title">Title to display (optional).</param>
    public void StartLoading(float duration, string title)
    {
        SetLoadingPanel(true);
        SetPausePanel(false);
        SetHUDPanel(false);
        SetDeathPanel(false);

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

    /// <summary>
    /// Callback triggered when the loading sequence finishes.
    /// </summary>
    private void OnLoadingFinished()
    {
        StartGame();
    }

    /// <summary>
    /// Activates or deactivates the loading panel.
    /// </summary>
    public void SetLoadingPanel(bool active)
    {
        if (loadingPanel != null) loadingPanel.SetActive(active);
    }

    /// <summary>
    /// Checks if the loading panel is currently active.
    /// </summary>
    public bool IsLoading => loadingPanel != null && loadingPanel.activeSelf;

    /// <summary>
    /// Checks if the death panel is currently active.
    /// </summary>
    public bool IsDeathPanelActive => deathPanel != null && deathPanel.activeSelf;

    /// <summary>
    /// Activates or deactivates the pause panel.
    /// </summary>
    public void SetPausePanel(bool active)
    {
        if (pausePanel != null) pausePanel.SetActive(active);
    }

    /// <summary>
    /// Activates or deactivates the HUD panel.
    /// </summary>
    public void SetHUDPanel(bool active)
    {
        if (hudPanel != null) hudPanel.SetActive(active);
    }

    /// <summary>
    /// Activates or deactivates the death panel.
    /// </summary>
    public void SetDeathPanel(bool active)
    {
        if (deathPanel != null) deathPanel.SetActive(active);
    }

    /// <summary>
    /// Activates or deactivates the complete panel.
    /// </summary>
    public void SetCompletePanel(bool active)
    {
        if (completePanel != null) completePanel.SetActive(active);
    }

    /// <summary>
    /// Checks if the complete panel is currently active.
    /// </summary>
    public bool IsCompletePanelActive => completePanel != null && completePanel.activeSelf;

    [Header("Game State")]
    /// <summary> Default duration for loading screens. </summary>
    [SerializeField] private float loadingDuration = 0.8f;
    /// <summary> Tracks whether the game is currently paused. </summary>
    private bool isPaused = false;
    /// <summary> Tracks whether the orange portal has been placed. </summary>
    private bool isOrangePortalPlaced = false;
    /// <summary> Tracks whether the blue portal has been placed. </summary>
    private bool isBluePortalPlaced = false;

    /// <summary>
    /// Processes menu-related inputs for pausing, restarting, and navigation.
    /// </summary>
    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (IsLoading || IsDeathPanelActive) return ;
            if (isPaused) Unpause();
            else Pause();
        }

        if (isPaused || IsDeathPanelActive)
        {
            if (Input.GetKeyDown(KeyCode.R))
            {
                RestartLevel();
            }
            else if (Input.GetKeyDown(KeyCode.M))
            {
                LoadMainMenu();
            }
            else if (Input.GetKeyDown(KeyCode.Q))
            {
                QuitGame();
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
            else if (Input.GetKeyDown(KeyCode.Q))
            {
                QuitGame();
            }
        }
    }

    /// <summary>
    /// Initializes the game menu sequence, typically called at level start.
    /// </summary>
    /// <param name="levelDisplayName">A friendly name for the current level.</param>
    public void StartupSequence(string levelDisplayName = null)
    {
        Time.timeScale = 1f;

        string title = !string.IsNullOrEmpty(levelDisplayName) ? levelDisplayName : SceneManager.GetActiveScene().name;
        StartLoading(loadingDuration, title);

        ToggleGameplayScripts(false);
        
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    /// <summary>
    /// Starts the game, enabling controls and HUD.
    /// </summary>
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

    /// <summary>
    /// Pauses the game, freezes time, and reveals the cursor.
    /// </summary>
    public void Pause()
    {
        isPaused = true;
        
        SetPausePanel(true);
        SetHUDPanel(false);

        Time.timeScale = 0f;

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        ToggleGameplayScripts(false);
    }

    /// <summary>
    /// Unpauses the game, restores time, and locks the cursor.
    /// </summary>
    public void Unpause()
    {
        isPaused = false;

        SetPausePanel(false);
        SetHUDPanel(true);

        Time.timeScale = 1f;

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        ToggleGameplayScripts(true);
    }

    /// <summary>
    /// Shows the Game Over screen and freezes gameplay.
    /// </summary>
    public void ShowGameOver()
    {
        SetDeathPanel(true);
        SetHUDPanel(false);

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

    /// <summary> Internal storage for the name of the next level to load. </summary>
    private string _nextLevelName;

    /// <summary>
    /// Shows the level completion screen and plays victory music.
    /// </summary>
    /// <param name="nextLevelName">The name of the next level to load.</param>
    public void ShowCompletePanel(string nextLevelName = null)
    {
        _nextLevelName = nextLevelName;
        SetCompletePanel(true);
        SetHUDPanel(false);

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

    /// <summary>
    /// Reloads the current scene.
    /// </summary>
    public void RestartLevel()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    /// <summary>
    /// Quits the application.
    /// </summary>
    public void QuitGame()
    {
        Application.Quit();
    }

    /// <summary>
    /// Loads the main menu scene.
    /// </summary>
    public void LoadMainMenu()
    {
        SceneManager.LoadScene("MainMenu");
    }

    /// <summary>
    /// Loads the next level in the build sequence or by name if specified.
    /// </summary>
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

    /// <summary>
    /// Enables or disables gameplay-related scripts (Movement, Aiming, Shooting).
    /// </summary>
    /// <param name="enable">Whether to enable or disable the scripts.</param>
    private void ToggleGameplayScripts(bool enable)
    {
        MouseLook[] mouseLooks = FindObjectsByType<MouseLook>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (var ml in mouseLooks) ml.enabled = enable;

        FPSInput[] inputs = FindObjectsByType<FPSInput>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (var inp in inputs) inp.enabled = enable;

        PortalShooting[] shooters = FindObjectsByType<PortalShooting>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (var ps in shooters) ps.enabled = enable;
    }

    /// <summary>
    /// Initializes and displays the HUD.
    /// </summary>
    private void LoadGUI()
    {
        SetHUDPanel(true);

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        ReloadPortalPointer();
    }

    /// <summary>
    /// Registers that the orange portal has been placed and updates the UI.
    /// </summary>
    public void PlaceOrangePortal()
    {
        isOrangePortalPlaced = true;
        ReloadPortalPointer();
    }

    /// <summary>
    /// Registers that the blue portal has been placed and updates the UI.
    /// </summary>
    public void PlaceBluePortal()
    {
        isBluePortalPlaced = true;
        ReloadPortalPointer();
    }

    /// <summary>
    /// Registers that the orange portal has been removed and updates the UI.
    /// </summary>
    public void UnplaceOrangePortal()
    {
        isOrangePortalPlaced = false;
        ReloadPortalPointer();
    }

    /// <summary>
    /// Registers that the blue portal has been removed and updates the UI.
    /// </summary>
    public void UnplaceBluePortal()
    {
        isBluePortalPlaced = false;
        ReloadPortalPointer();
    }

    /// <summary>
    /// Forces a refresh of the portal status indicator icons.
    /// </summary>
    private void ReloadPortalPointer()
    {
        UpdatePortalIcons(isBluePortalPlaced, isOrangePortalPlaced);
    }

    /// <summary>
    /// Updates the crosshair icon based on interaction state.
    /// </summary>
    /// <param name="active">True if interacting/active, false otherwise.</param>
    public void SetCrosshairIcon(bool active)
    {
        if (crosshairImage != null && crosshairSprites.Length >= 2)
        {
            crosshairImage.sprite = active ? crosshairSprites[1] : crosshairSprites[0];
        }
    }

    /// <summary>
    /// Updates the portal indicator icons based on which portals are placed.
    /// </summary>
    /// <param name="bluePlaced">True if the blue portal is placed.</param>
    /// <param name="orangePlaced">True if the orange portal is placed.</param>
    public void UpdatePortalIcons(bool bluePlaced, bool orangePlaced)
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
}

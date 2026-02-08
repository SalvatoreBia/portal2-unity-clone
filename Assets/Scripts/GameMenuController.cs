using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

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

    [Tooltip("Image component for the center crosshair.")]
    [SerializeField] private Image crosshairImage;
    [Tooltip("Image component for the portal indicator.")]
    [SerializeField] private Image portalPointerImage;

    [Header("Loading Components")]
    [Tooltip("Component for the loading duck animation.")]
    [SerializeField] private LoadingDuck loadingDuck;

    [Tooltip("Text component for the loading title.")]
    [SerializeField] private TMPro.TMP_Text loadingTitleText;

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
    [SerializeField] private float loadingDuration = 0.8f;
    private bool isPaused = false;
    private bool isOrangePortalPlaced = false;
    private bool isBluePortalPlaced = false;

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (IsLoading || IsDeathPanelActive) return;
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
    /// Initializes the game menu sequence.
    /// </summary>
    public void StartupSequence(string levelDisplayName = null)
    {
        // Ensure time is running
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
    /// Pauses the game.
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
    /// Unpauses the game.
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
    /// Shows the Game Over screen.
    /// </summary>
    public void ShowGameOver()
    {
        SetDeathPanel(true);
        SetHUDPanel(false);

        Time.timeScale = 0f;

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        ToggleGameplayScripts(false);
        ToggleGameplayScripts(false);

        if (deathSound != null && _uiAudioSource != null)
        {
            float vol = PlayerPrefs.GetFloat("EffectsVolume", 1.0f);
            _uiAudioSource.PlayOneShot(deathSound, vol);
        }
    }

    /// <summary>
    /// Shows the Level Complete screen.
    /// </summary>
    private string _nextLevelName;

    /// <summary>
    /// Shows the Level Complete screen.
    /// </summary>
    /// <param name="nextLevelName">The name of the next level to load, if any.</param>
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
                Debug.Log("Last level reached. Returning to main menu or staying here.");
            }
        }
    }


    private void ToggleGameplayScripts(bool enable)
    {
        // MouseLook
        MouseLook[] mouseLooks = FindObjectsByType<MouseLook>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (var ml in mouseLooks) ml.enabled = enable;

        // Player Input
        FPSInput[] inputs = FindObjectsByType<FPSInput>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (var inp in inputs) inp.enabled = enable;

        // Portal Shooting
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

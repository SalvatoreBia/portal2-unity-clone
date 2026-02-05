using UnityEngine;
using UnityEngine.SceneManagement;

public class GameMenuManager : MonoBehaviour, IGameManager
{
    [SerializeField] private GameMenuController controller;
    [SerializeField] private float loadingDuration = 0.8f;

    private bool isPaused = false;
    private bool isOrangePortalPlaced = false;
    private bool isBluePortalPlaced = false;

    void Awake()
    {
        Managers.GameMenu = this;
    }

    void OnDestroy()
    {
        if (Managers.GameMenu == this)
            Managers.GameMenu = null;
    }

    public ManagerStatus status { get; private set; }

    public void Startup()
    {
        Debug.Log("GameMenuManager starting...");
        status = ManagerStatus.Initializing;

        if (controller == null)
        {
            Debug.LogError("GameMenuController not found in the scene!");
        }
        
        // ASSICURA CHE IL TEMPO SCORRA (Reset TimeScale)
        Time.timeScale = 1f;

        // Assicurati che il gioco parta in stato di "Loading"
        if (controller != null)
        {
            controller.StartLoading(loadingDuration, SceneManager.GetActiveScene().name);
        }

        ToggleGameplayScripts(false);
        
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        status = ManagerStatus.Started;
    }

    public void StartGame()
    {
        if (controller != null)
        {
            controller.SetLoadingPanel(false);
            controller.SetUIDPanel(true);
        }

        // Abilita controlli
        ToggleGameplayScripts(true);

        // Assicura che il cursore sia bloccato per il gameplay
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        loadGUI();
        
        // Sicurezza aggiuntiva
        Time.timeScale = 1f;
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (controller != null && (controller.IsLoading || controller.IsDeathPanelActive)) return;
            if (isPaused) Unpause();
            else Pause();
        }
    }

    public void Pause()
    {
        isPaused = true;
        
        if (controller != null)
        {
            controller.SetPausePanel(true);
            controller.SetUIDPanel(false);
        }

        // Blocca il tempo
        Time.timeScale = 0f;

        // Sblocca il cursore per poter cliccare i pulsanti del menu
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        // Disabilita controlli e movimento camera per "bloccare" il gioco completamente
        ToggleGameplayScripts(false);
    }

    public void Unpause()
    {
        isPaused = false;

        if (controller != null)
        {
            controller.SetPausePanel(false);
            controller.SetUIDPanel(true);
        }

        // Ripristina il tempo
        Time.timeScale = 1f;

        // Blocca il cursore e lo nasconde (ritorno al gameplay)
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        // Riabilita controlli
        ToggleGameplayScripts(true);
    }

    public void ShowGameOver()
    {
        if (controller != null)
        {
            controller.SetDeathPanel(true);
            controller.SetUIDPanel(false);
        }

        // Blocca il tempo
        Time.timeScale = 0f;

        // Sblocca il cursore per poter cliccare i pulsanti del menu
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        // Disabilita controlli e movimento camera per "bloccare" il gioco completamente
        ToggleGameplayScripts(false);
    }

    public void RestartLevel()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    private void ToggleGameplayScripts(bool enable)
    {
        // Gestione MouseLook (Camera Rotation)
        MouseLook[] mouseLooks = FindObjectsByType<MouseLook>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (var ml in mouseLooks) ml.enabled = enable;

        // Gestione movimento/input giocatore
        FPSInput[] inputs = FindObjectsByType<FPSInput>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (var inp in inputs) inp.enabled = enable;

        // Gestione sparo portali
        PortalShooting[] shooters = FindObjectsByType<PortalShooting>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (var ps in shooters) ps.enabled = enable;
    }

    public void QuitGame()
    {
        Application.Quit();
    }

    public void LoadMainMenu()
    {
        SceneManager.LoadScene("MainMenu");
    }

    public void loadGUI()
    {
        if (controller != null)
        {
            controller.SetUIDPanel(true);
        }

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
        if (controller != null)
        {
            controller.UpdatePortalIcons(isBluePortalPlaced, isOrangePortalPlaced);
        }
    }

    public void SetCrosshairState(bool canPlace)
    {
        if (controller != null)
        {
            controller.SetCrosshairIcon(canPlace);
        }
    }
}

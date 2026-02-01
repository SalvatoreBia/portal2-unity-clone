using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class GameMenuManager : MonoBehaviour, IGameManager
{
    [SerializeField] private GameObject loadingPanel;
    [SerializeField] private GameObject pausePanel;
    [SerializeField] private GameObject uidPanel;

    [Header("Pointers")]
    [SerializeField] private Sprite[] pointerSprites;
    [SerializeField] private Sprite[] portalPointerSprites;

    private bool isPaused = false;
    private bool isOrangePortalPlaced = false;
    private bool isBluePortalPlaced = false;

    [SerializeField] private Image pointerImage;
    [SerializeField] private Image portalPointerImage;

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

        // ASSICURA CHE IL TEMPO SCORRA (Reset TimeScale)
        // Se ricarichiamo la scena mentre eravamo in pausa, TimeScale rimane a 0.
        // Dobbiamo ripristinarlo.
        Time.timeScale = 1f;

        // Assicurati che il gioco parta in stato di "Loading"
        if (loadingPanel != null)
        {
            loadingPanel.SetActive(true);
        }
        if (pausePanel != null)
        {
            pausePanel.SetActive(false);
        }

        if (uidPanel != null)
        {
            uidPanel.SetActive(false);
        }

        ToggleGameplayScripts(false);
        
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        status = ManagerStatus.Started;
    }

    public void StartGame()
    {
        // Nascondi loading
        if (loadingPanel != null)
        {
            loadingPanel.SetActive(false);
        }

        // Mostra HUD
        if (uidPanel != null)
        {
            uidPanel.SetActive(true);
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
        // Input per testare la pausa (Tasto Escape)
        // Permetti la pausa SOLO se il loading panel non è attivo (gioco iniziato)
        if (loadingPanel != null && loadingPanel.activeSelf) return;

        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (isPaused) Unpause();
            else Pause();
        }
    }

    public void Pause()
    {
        isPaused = true;
        
        // Attiva il pannello
        if (pausePanel != null) 
            pausePanel.SetActive(true);

        // Nascondi HUD che da fastidio
        if (uidPanel != null)
            uidPanel.SetActive(false);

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

        // Disattiva il pannello
        if (pausePanel != null) 
            pausePanel.SetActive(false);

        // Mostra HUD
        if (uidPanel != null)
            uidPanel.SetActive(true);

        // Ripristina il tempo
        Time.timeScale = 1f;

        // Blocca il cursore e lo nasconde (ritorno al gameplay)
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        // Riabilita controlli
        ToggleGameplayScripts(true);
    }

    private void ToggleGameplayScripts(bool enable)
    {
        // Gestione MouseLook (Camera Rotation)
        // Usa FindObjectsInactive.Include per trovarli anche se sono stati disabilitati in precedenza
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
        Debug.Log("Quitting game...");
        Application.Quit();
    }

    public void LoadMainMenu()
    {
        Debug.Log("Loading main menu...");
        SceneManager.LoadScene("MainMenu");
    }

    public void loadGUI()
    {
        if (uidPanel != null)
        {
            uidPanel.SetActive(true);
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
        // Assicurati che l'array abbia abbastanza sprite per evitare errori
        if (portalPointerSprites == null || portalPointerSprites.Length < 4) return;

        // CASO 1: Entrambi i portali sono piazzati -> Immagine 1 (Indice 0)
        // L'icona è completamente "svuotata"
        if (isBluePortalPlaced && isOrangePortalPlaced)
        {
            portalPointerImage.sprite = portalPointerSprites[0];
        }
        // CASO 2: Solo il Blu è piazzato -> Immagine 3 (Indice 2)
        else if (isBluePortalPlaced && !isOrangePortalPlaced)
        {
            portalPointerImage.sprite = portalPointerSprites[2];
        }
        // CASO 3: Solo l'Arancione è piazzato -> Immagine 2 (Indice 1)
        else if (!isBluePortalPlaced && isOrangePortalPlaced)
        {
            portalPointerImage.sprite = portalPointerSprites[1];
        }
        // CASO 4: Nessun portale piazzato -> L'ultima immagine (Indice 3)
        // Stato iniziale: mirino "pieno"
        else
        {
            portalPointerImage.sprite = portalPointerSprites[3];
        }
    }

    public void activePointer()
    {
        pointerImage.sprite = pointerSprites[1];
    }

    public void deactivePointer()
    {
        pointerImage.sprite = pointerSprites[0];
    }
}

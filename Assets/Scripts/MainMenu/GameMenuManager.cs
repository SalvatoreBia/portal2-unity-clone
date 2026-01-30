using UnityEngine;
using UnityEngine.SceneManagement;

public class GameMenuManager : MonoBehaviour
{
    [SerializeField] private GameObject loadingPanel;
    [SerializeField] private GameObject pausePanel;
    [SerializeField] private GameObject uidPanel;

    private bool isPaused = false;

    void Start()
    {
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

        // Disabilita tutto l'input del giocatore durante il caricamento
        ToggleGameplayScripts(false);
        
        // Cursore libero o nascosto durante il caricamento? 
        // Solitamente nascosto o libero. Mettiamo bloccato/nascosto per ora, 
        // oppure libero se vuoi che l'utente veda il mouse. 
        // Se "non può fare nulla", meglio nasconderlo o lasciarlo fermo.
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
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
}

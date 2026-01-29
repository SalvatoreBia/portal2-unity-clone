using UnityEngine;
using UnityEngine.SceneManagement; // Necessario per cambiare scene

public class MenuManager : MonoBehaviour
{
    [Header("Pannelli UI")]
    public GameObject mainMenuPanel;
    public GameObject settingsPanel;
    public GameObject creditsPanel;
    public GameObject levelsPanel;

    void Start()
    {
        // All'avvio, mostriamo solo il menu principale
        ShowMainMenu();
    }

    // --- Gestione Pannelli ---

    public void ShowMainMenu()
    {
        DeactivateAllPanels();
        mainMenuPanel.SetActive(true);
    }

    public void ShowLevels()
    {
        DeactivateAllPanels();
        levelsPanel.SetActive(true);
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
        mainMenuPanel.SetActive(false);
        settingsPanel.SetActive(false);
        creditsPanel.SetActive(false);
        levelsPanel.SetActive(false);
    }

    // --- Azioni Comuni ---

    public void StartGame(string sceneName)
    {
        SceneManager.LoadScene(sceneName);
    }

    public void QuitGame()
    {
        Debug.Log("Il gioco sta chiudendo...");
        Application.Quit();
    }
}
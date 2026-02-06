using UnityEngine;
using UnityEngine.SceneManagement; // Necessario per cambiare scene
using UnityEngine.UI;
using System.Collections;

public class MenuManager : MonoBehaviour
{
    [Header("Pannelli UI")]
    public GameObject mainMenuPanel;
    public GameObject settingsPanel;
    public GameObject creditsPanel;
    public GameObject levelsPanel;

    [Header("Impostazioni Audio")]
    public Slider musicSlider;
    public Slider effectsSlider;
    public AudioSource menuMusic;
    
    [Header("UI Sounds")]
    public AudioClip hoverSound;
    public AudioClip clickSound;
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

    void Start()
    {
        Debug.Log("MenuManager: Start called.");

        // All'avvio, mostriamo solo il menu principale
        ShowMainMenu();

        // --- Gestione Audio Standalone con PlayerPrefs ---

        // Configurazione Slider Musica
        if (musicSlider != null)
        {
            // Carica volume salvato (default 1.0f)
            float savedMusicVolume = PlayerPrefs.GetFloat("MusicVolume", 1.0f);
            Debug.Log($"MenuManager: Loading Music Volume: {savedMusicVolume}");
            
            musicSlider.value = savedMusicVolume;

            // Applica volume alla musica del menu se presente
            if (menuMusic != null) 
            {
                menuMusic.volume = savedMusicVolume;
                if (!menuMusic.isPlaying) menuMusic.Play();
            }

            // Listener per aggiornare PlayerPrefs e AudioSource
            musicSlider.onValueChanged.AddListener(value => {
                PlayerPrefs.SetFloat("MusicVolume", value);
                PlayerPrefs.Save(); // Salva immediatamente per persistenza
                if (menuMusic != null) menuMusic.volume = value;
            });
        }
        else
        {
             Debug.LogWarning("MenuManager: 'musicSlider' is NOT assigned!");
        }

        // Configurazione Slider Effetti
        if (effectsSlider != null)
        {
            // Carica volume salvato (default 1.0f)
            float savedEffectsVolume = PlayerPrefs.GetFloat("EffectsVolume", 1.0f);
            Debug.Log($"MenuManager: Loading Effects Volume: {savedEffectsVolume}");
            
            effectsSlider.value = savedEffectsVolume;

            // Listener per aggiornare PlayerPrefs
            effectsSlider.onValueChanged.AddListener(value => {
                PlayerPrefs.SetFloat("EffectsVolume", value);
                PlayerPrefs.Save();
            });
        }
        else
        {
             Debug.LogWarning("MenuManager: 'effectsSlider' is NOT assigned!");
        }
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
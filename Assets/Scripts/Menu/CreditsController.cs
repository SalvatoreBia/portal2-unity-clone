using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections.Generic;

/// <summary>
/// Manages the credits sequence in the End scene.
/// Handles scrolling of UI elements, background music playback, and scene transitions.
/// </summary>
public class CreditsController : MonoBehaviour
{
    [Header("Scrolling Settings")]
    [Tooltip("List of UI RectTransforms to scroll. The LAST element is treated as the Logo.")]
    public List<RectTransform> creditsElements;

    [Tooltip("Vertical speed of the scrolling elements.")]
    public float scrollSpeed = 50f;

    [Tooltip("Spacing between elements.")]
    public float itemSpacing = 100f;

    [Tooltip("The local Y position where the Logo (last element) should stop scrolling.")]
    public float logoStopY = 0f;

    [Header("Audio Settings")]
    [Tooltip("The background music for the credits.")]
    public AudioClip creditsMusic;

    [Tooltip("AudioSource component to play the music.")]
    public AudioSource audioSource;

    [Header("End Sequence")]
    [Tooltip("GameObject to enable when the logo stops at the center.")]
    public GameObject bottomObject;

    /// <summary>
    /// Initializes positions and starts audio playback.
    /// </summary>
    private void Start()
    {
        InitializePositions();
        InitializeAudio();
    }

    /// <summary>
    /// Handles input and updates scrolling logic every frame.
    /// </summary>
    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            LoadMainMenu();
        }

        ScrollElements();
    }

    /// <summary>
    /// Sets up the initial positions of all credit elements off-screen.
    /// </summary>
    private void InitializePositions()
    {
        Canvas canvas = GetComponentInParent<Canvas>();
        float startY = -Screen.height / 2f;

        if (canvas != null)
        {
            RectTransform canvasRect = canvas.GetComponent<RectTransform>();
            startY = -(canvasRect.rect.height / 2f);
        }

        float currentY = startY;

        for (int i = 0; i < creditsElements.Count; i++)
        {
            if (creditsElements[i] == null) continue;

            RectTransform rt = creditsElements[i];

            // Position center based on height
            currentY -= rt.rect.height / 2f;
            rt.anchoredPosition = new Vector2(rt.anchoredPosition.x, currentY);

            // Prepare Y for the next item
            currentY -= (rt.rect.height / 2f + itemSpacing);
        }
    }

    /// <summary>
    /// Configures and plays the background music.
    /// </summary>
    private void InitializeAudio()
    {
        if (audioSource == null)
            audioSource = gameObject.AddComponent<AudioSource>();

        if (creditsMusic != null)
        {
            audioSource.clip = creditsMusic;
            audioSource.loop = false;
            
            float savedMusicVolume = PlayerPrefs.GetFloat("MusicVolume", 1.0f);
            audioSource.volume = savedMusicVolume;

            audioSource.Play();
            StartCoroutine(EndCreditsRoutine(creditsMusic.length));
        }
        else
        {
            Debug.LogWarning("CreditsController: No music clip assigned! Using default duration.");
            StartCoroutine(EndCreditsRoutine(140f));
        }
    }

    /// <summary>
    /// Moves elements upwards and handles the stop logic for the final element (Logo).
    /// </summary>
    private void ScrollElements()
    {
        if (creditsElements == null) return;

        for (int i = 0; i < creditsElements.Count; i++)
        {
            RectTransform element = creditsElements[i];
            if (element == null) continue;

            bool isLastElement = (i == creditsElements.Count - 1);

            if (isLastElement)
            {
                HandleLogoMovement(element);
            }
            else
            {
                // Move regular elements upwards indefinitely
                element.anchoredPosition += Vector2.up * scrollSpeed * Time.deltaTime;
            }
        }
    }

    /// <summary>
    /// Handles the specific movement and stopping logic for the logo element.
    /// </summary>
    /// <param name="element">The RectTransform of the logo.</param>
    private void HandleLogoMovement(RectTransform element)
    {
        if (element.anchoredPosition.y < logoStopY)
        {
            element.anchoredPosition += Vector2.up * scrollSpeed * Time.deltaTime;
        }
        else
        {
            if (bottomObject != null && !bottomObject.activeSelf)
            {
                bottomObject.SetActive(true);
            }
        }
    }

    /// <summary>
    /// Waits for the music to finish before returning to the main menu.
    /// </summary>
    /// <param name="duration">Duration to wait in seconds.</param>
    private System.Collections.IEnumerator EndCreditsRoutine(float duration)
    {
        yield return new WaitForSeconds(duration);
        LoadMainMenu();
    }

    /// <summary>
    /// Loads the Main Menu scene.
    /// </summary>
    private void LoadMainMenu()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        SceneManager.LoadScene("MainMenu");
    }
}

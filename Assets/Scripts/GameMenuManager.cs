using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Implements the IGameManager interface to manage the game menu's lifecycle and interactions.
/// Acts as a bridge between the core Managers system and the GameMenuController.
/// </summary>
public class GameMenuManager : MonoBehaviour, IGameManager
{
    /// <summary> Reference to the controller that handles the actual UI logic and panels. </summary>
    [SerializeField] private GameMenuController controller;

    /// <summary> Reference to the level configuration asset for scene display names and progression. </summary>
    [SerializeField] private LevelConfiguration levelConfig;

    /// <summary>
    /// Registers this manager with the global Managers system on Awake.
    /// </summary>
    void Awake()
    {
        Managers.GameMenu = this;
    }

    /// <summary>
    /// Clears the static reference to this manager when destroyed.
    /// </summary>
    void OnDestroy()
    {
        if (Managers.GameMenu == this)
            Managers.GameMenu = null;
    }

    /// <summary>
    /// Current status of the manager within its lifecycle.
    /// </summary>
    public ManagerStatus status { get; private set; }

    /// <summary>
    /// Initializes the manager and triggers the GameMenuController's startup sequence.
    /// </summary>
    public void Startup()
    {
        Debug.Log("GameMenuManager starting...");
        status = ManagerStatus.Initializing;

        if (controller == null)
        {
            Debug.LogError("GameMenuController not found in the scene!");
        }
        else
        {
            string currentScene = SceneManager.GetActiveScene().name;
            string displayName = currentScene;

            if (levelConfig != null)
            {
                displayName = levelConfig.GetLevelDisplayName(currentScene);
            }

            controller.StartupSequence(displayName);
        }

        status = ManagerStatus.Started;
    }

    /// <summary> Triggers the game start sequence. </summary>
    public void StartGame() => controller?.StartGame();

    /// <summary> Pauses the game. </summary>
    public void Pause() => controller?.Pause();

    /// <summary> Unpauses the game. </summary>
    public void Unpause() => controller?.Unpause();

    /// <summary> Displays the game over screen. </summary>
    public void ShowGameOver() => controller?.ShowGameOver();

    /// <summary> Updates UI to show orange portal as placed. </summary>
    public void PlaceOrangePortal() => controller?.PlaceOrangePortal();

    /// <summary> Updates UI to show blue portal as placed. </summary>
    public void PlaceBluePortal() => controller?.PlaceBluePortal();

    /// <summary> Updates UI to show orange portal as unplaced. </summary>
    public void UnplaceOrangePortal() => controller?.UnplaceOrangePortal();

    /// <summary> Updates UI to show blue portal as unplaced. </summary>
    public void UnplaceBluePortal() => controller?.UnplaceBluePortal();

    /// <summary> Updates the crosshair icon state. </summary>
    /// <param name="canPlace">Whether a portal can be placed at the current aim point.</param>
    public void SetCrosshairState(bool canPlace) => controller?.SetCrosshairIcon(canPlace);

    /// <summary> Show the tooltip with the given text. </summary>
    /// <param name="text">Text to display in the tooltip.</param>
    public void ShowTooltip(string text) => controller?.ShowTooltip(text);

    /// <summary> Hide the tooltip. </summary>
    public void HideTooltip() => controller?.HideTooltip();

    /// <summary>
    /// Handles the level complete sequence, including unlocking the next level and showing the completion panel.
    /// </summary>
    public void ShowLevelComplete()
    {
        string currentScene = SceneManager.GetActiveScene().name.Trim();
        string nextLevel = null;

        if (levelConfig != null)
        {
            nextLevel = levelConfig.GetNextLevel(currentScene);
            
            if (!string.IsNullOrEmpty(nextLevel))
            {
                // Next level exists: Unlock it and show completion panel
                PlayerPrefs.SetInt(nextLevel, 1);
                PlayerPrefs.Save();
                
                controller?.ShowCompletePanel(nextLevel);
            }
            else
            {
                // No next level: This was the last one. Go directly to End scene.
                SceneManager.LoadScene("End");
            }
        }
        else
        {
            Debug.LogWarning("LevelConfiguration not assigned in GameMenuManager!");
            controller?.ShowCompletePanel(null);
        }
    }
}

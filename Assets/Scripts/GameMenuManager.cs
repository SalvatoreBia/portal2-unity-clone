using UnityEngine;
using UnityEngine.SceneManagement;

public class GameMenuManager : MonoBehaviour, IGameManager
{
    [SerializeField] private GameMenuController controller;

    [SerializeField] private LevelConfiguration levelConfig;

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

    public void StartGame() => controller?.StartGame();

    public void Pause() => controller?.Pause();

    public void Unpause() => controller?.Unpause();

    public void ShowGameOver() => controller?.ShowGameOver();

    public void PlaceOrangePortal() => controller?.PlaceOrangePortal();

    public void PlaceBluePortal() => controller?.PlaceBluePortal();

    public void UnplaceOrangePortal() => controller?.UnplaceOrangePortal();

    public void UnplaceBluePortal() => controller?.UnplaceBluePortal();

    public void SetCrosshairState(bool canPlace) => controller?.SetCrosshairIcon(canPlace);

    public void ShowLevelComplete()
    {
        string currentScene = SceneManager.GetActiveScene().name.Trim();
        string nextLevel = null;

        if (levelConfig != null)
        {
            nextLevel = levelConfig.GetNextLevel(currentScene);
            if (!string.IsNullOrEmpty(nextLevel))
            {
                PlayerPrefs.SetInt(nextLevel, 1);
                PlayerPrefs.Save();
            }
            else
            {
                Debug.Log("Last level reached or level not found in configuration.");
            }
        }
        else
        {
            Debug.LogWarning("LevelConfiguration not assigned in GameMenuManager!");
            // Fallback to old behavior if config is missing? 
            // Better to warn user. But maybe fail safe for now utilizing basic build index if wanted.
            // But per request, strict adherence to order is preferred.
        }

        controller?.ShowCompletePanel(nextLevel);
    }
}

using UnityEngine;
using UnityEngine.SceneManagement;

public class GameMenuManager : MonoBehaviour, IGameManager
{
    [SerializeField] private GameMenuController controller;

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
            controller.StartupSequence();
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
}

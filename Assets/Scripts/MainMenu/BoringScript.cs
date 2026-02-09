using UnityEngine;

/// <summary>
/// Handles hidden interactions in the main menu, such as resetting progress or unlocking all levels
/// through specific sequences of clicks on designated objects.
/// </summary>
public class BoringScript : MonoBehaviour
{
    [Header("Target Objects")]
    /// <summary>
    /// The GameObject that triggers a progress reset when clicked multiple times.
    /// </summary>
    public GameObject resetObject;

    /// <summary>
    /// The GameObject that triggers level unlocking when clicked multiple times.
    /// </summary>
    public GameObject unlockObject;

    [Header("Settings")]
    /// <summary>
    /// The maximum allowable time interval (in seconds) between consecutive clicks 
    /// for them to be counted towards the hidden feature activation.
    /// </summary>
    public float clickTimeLimit = 1.0f;

    [Header("References")]
    /// <summary>
    /// Reference to the MenuManager to execute progress reset or level unlocking.
    /// </summary>
    public MenuManager menuManager;

    /// <summary>
    /// Tracks the number of consecutive clicks on the reset object.
    /// </summary>
    private int _resetClicks = 0;

    /// <summary>
    /// Tracks the number of consecutive clicks on the unlock object.
    /// </summary>
    private int _unlockClicks = 0;

    /// <summary>
    /// Stores the timestamp of the last click on the reset object.
    /// </summary>
    private float _lastResetClickTime;

    /// <summary>
    /// Stores the timestamp of the last click on the unlock object.
    /// </summary>
    private float _lastUnlockClickTime;

    /// <summary>
    /// Checks for mouse input every frame to handle potential clicks on hidden feature objects.
    /// </summary>
    void Update()
    {
        if (Input.GetMouseButtonDown(0))
        {
            HandleInput();
        }
    }

    /// <summary>
    /// Casts a ray from the camera to the mouse position to detect if a target object was clicked.
    /// </summary>
    private void HandleInput()
    {
        if (Camera.main == null) return;

        Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
        RaycastHit hit;

        if (Physics.Raycast(ray, out hit))
        {
            if (resetObject != null && hit.collider.gameObject == resetObject)
            {
                HandleResetClick();
            }
            else if (unlockObject != null && hit.collider.gameObject == unlockObject)
            {
                HandleUnlockClick();
            }
        }
    }

    /// <summary>
    /// Processes successive clicks on the reset object and triggers ResetProgress in MenuManager after 3 clicks.
    /// </summary>
    private void HandleResetClick()
    {
        if (Time.time - _lastResetClickTime > clickTimeLimit)
        {
            _resetClicks = 0;
        }

        _resetClicks++;
        _lastResetClickTime = Time.time;

        if (_resetClicks >= 3)
        {
            Debug.Log("Hidden Feature Detected: Resetting Progress");
            if (menuManager != null)
            {
                menuManager.ResetProgress();
            }
            _resetClicks = 0;
        }
    }

    /// <summary>
    /// Processes successive clicks on the unlock object and triggers UnlockAllLevels in MenuManager after 3 clicks.
    /// </summary>
    private void HandleUnlockClick()
    {
        if (Time.time - _lastUnlockClickTime > clickTimeLimit)
        {
            _unlockClicks = 0;
        }

        _unlockClicks++;
        _lastUnlockClickTime = Time.time;

        if (_unlockClicks >= 3)
        {
            Debug.Log("Hidden Feature Detected: Unlocking All Levels");
            if (menuManager != null)
            {
                menuManager.UnlockAllLevels();
            }
            _unlockClicks = 0;
        }
    }
}

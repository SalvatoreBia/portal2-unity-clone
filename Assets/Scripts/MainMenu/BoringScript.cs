using UnityEngine;

public class BoringScript : MonoBehaviour
{
    [Header("Target Objects")]
    public GameObject resetObject;
    public GameObject unlockObject;

    [Header("Settings")]
    public float clickTimeLimit = 1.0f; // Max time between clicks to count as consecutive

    [Header("References")]
    public MenuManager menuManager;

    private int _resetClicks = 0;
    private int _unlockClicks = 0;
    private float _lastResetClickTime;
    private float _lastUnlockClickTime;

    void Update()
    {
        if (Input.GetMouseButtonDown(0))
        {
            HandleInput();
        }
    }

    private void HandleInput()
    {
        if (Camera.main == null) return;

        Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
        RaycastHit hit;

        if (Physics.Raycast(ray, out hit))
        {
            // Check for Reset Object
            if (resetObject != null && hit.collider.gameObject == resetObject)
            {
                HandleResetClick();
            }
            // Check for Unlock Object
            else if (unlockObject != null && hit.collider.gameObject == unlockObject)
            {
                HandleUnlockClick();
            }
        }
    }

    private void HandleResetClick()
    {
        // Reset counter if too much time has passed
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
            _resetClicks = 0; // Reset after activation
        }
    }

    private void HandleUnlockClick()
    {
        // Reset counter if too much time has passed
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
            _unlockClicks = 0; // Reset after activation
        }
    }
}

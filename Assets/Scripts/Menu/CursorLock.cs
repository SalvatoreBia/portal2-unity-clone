using UnityEngine;

[RequireComponent(typeof(Camera))]
public class CursorLock : MonoBehaviour
{
    private Camera _camera;

    /// <summary>
    /// Initializes the camera reference and locks the cursor.
    /// </summary>
    void Start()
    {
        _camera = GetComponent<Camera>();

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }
}

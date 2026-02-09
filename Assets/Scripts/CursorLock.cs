using UnityEngine;

/// <summary>
/// Simple utility script to lock the cursor to the center of the screen and hide it during gameplay.
/// </summary>
[RequireComponent(typeof(Camera))]
public class CursorLock : MonoBehaviour
{
    /// <summary> Reference to the Camera component attached to this object. </summary>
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

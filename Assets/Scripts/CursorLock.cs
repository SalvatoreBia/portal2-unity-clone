using UnityEngine;

[RequireComponent(typeof(Camera))]
public class CursorLock : MonoBehaviour
{
    private Camera _camera;
    void Start()
    {
         _camera = GetComponent<Camera>();

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }
}

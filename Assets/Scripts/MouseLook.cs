using UnityEngine;

/// <summary>
/// Handles camera and object rotation based on mouse input. 
/// Supports independent or combined horizontal and vertical rotation.
/// </summary>
public class MouseLook : MonoBehaviour
{
    /// <summary>
    /// Specifies which axes the mouse input should affect.
    /// </summary>
    public enum RotAxis
    {
        /// <summary> Rotate on both X (horizontal) and Y (vertical) axes. </summary>
        MouseXandY = 0,
        /// <summary> Rotate only on the X (horizontal) axis. </summary>
        MouseX = 1,
        /// <summary> Rotate only on the Y (vertical) axis. </summary>
        MouseY = 2
    }

    public RotAxis axes = RotAxis.MouseXandY;
    public float sensHor = 9.0f;
    public float sensVer = 9.0f;
    public float minVert = -90;
    public float maxVert = 90;

    private float _rotX = 0;
    private bool _dead;

    /// <summary>
    /// Configures the Rigidbody to prevent physics-based rotation interference.
    /// Loads sensitivity from PlayerPrefs.
    /// </summary>
    void Start()
    {
        Rigidbody body = GetComponent<Rigidbody>();
        if (body != null)
            body.freezeRotation = true;

        float sensitivity = PlayerPrefs.GetFloat("MouseSensitivity", 9.0f);
        sensHor = sensitivity;
        sensVer = sensitivity;

        _dead = false;
    }

    /// <summary>
    /// Updates the sensitivity at runtime.
    /// </summary>
    /// <param name="sensitivity">The new sensitivity value.</param>
    public void UpdateSensitivity(float sensitivity)
    {
        sensHor = sensitivity;
        sensVer = sensitivity;
    }

    /// <summary>
    /// Reads mouse input and applies rotation to the transform based on the selected axes.
    /// </summary>
    void Update()
    {
        if (_dead) return;

        if (axes == RotAxis.MouseX)
        {
            transform.Rotate(0, Input.GetAxis("Mouse X") * sensHor, 0);
        }
        else if (axes == RotAxis.MouseY)
        {
            _rotX -= Input.GetAxis("Mouse Y") * sensVer;
            _rotX = Mathf.Clamp(_rotX, minVert, maxVert);

            float rotY = transform.localEulerAngles.y;

            transform.localEulerAngles = new Vector3(_rotX, rotY, 0);
        }
        else
        {
            _rotX -= Input.GetAxis("Mouse Y") * sensVer;
            _rotX = Mathf.Clamp(_rotX, minVert, maxVert);

            float delta = Input.GetAxis("Mouse X") * sensHor;
            float rotY = transform.localEulerAngles.y + delta;

            transform.localEulerAngles = new Vector3(_rotX, rotY, 0);
        }
    }

    /// <summary>
    /// Explicitly sets the vertical pitch of the camera.
    /// </summary>
    /// <param name="pitchDegrees">The target pitch in degrees.</param>
    public void SetPitch(float pitchDegrees)
    {
        if (axes == RotAxis.MouseX) return;

        _rotX = Mathf.Clamp(pitchDegrees, minVert, maxVert);

        Vector3 localEuler = transform.localEulerAngles;
        localEuler.x = _rotX;
        localEuler.z = 0f;
        transform.localEulerAngles = localEuler;
    }

    /// <summary>
    /// Disables mouse input processing.
    /// </summary>
    public void Stop()
    {
        _dead = true;
    }

    /// <summary>
    /// Re-enables mouse input processing.
    /// </summary>
    public void Resume()
    {
        _dead = false;
    }
}

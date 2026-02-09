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

    /// <summary> The active rotation axes for this component. </summary>
    public RotAxis axes = RotAxis.MouseXandY;
    /// <summary> Horizontal sensitivity. </summary>
    public float sensHor = 9.0f;
    /// <summary> Vertical sensitivity. </summary>
    public float sensVer = 9.0f;
    /// <summary> Minimum vertical angle (look down limit). </summary>
    public float minVert = -90;
    /// <summary> Maximum vertical angle (look up limit). </summary>
    public float maxVert = 90;

    /// <summary> Current vertical rotation state. </summary>
    private float _rotX = 0;
    /// <summary> Tracks whether input is currently disabled. </summary>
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

using UnityEngine;

/// <summary>
/// Manages a sliding door mechanism with left and right door panels.
/// Supports opening, closing, and toggling states with optional audio feedback.
/// </summary>
public class Door : MonoBehaviour
{
    public Transform leftDoor;
    public Transform rightDoor;
    
    [Tooltip("Distance the doors slide open along the local X axis")]
    public float openDistance = 1.0f;
    public float speed = 5.0f;

    private Vector3 _initialLeftPos;
    private Vector3 _initialRightPos;
    private bool _isOpen;

    [Header("Audio")]
    [SerializeField] private SoundSource _soundSource;

    /// <summary>
    /// Stores the initial positions of the door panels.
    /// </summary>
    void Start()
    {
        if (leftDoor) _initialLeftPos = leftDoor.localPosition;
        if (rightDoor) _initialRightPos = rightDoor.localPosition;
    }

    /// <summary>
    /// Smoothly interpolates the door panels towards their target positions based on the current state.
    /// </summary>
    void Update()
    {
        if (leftDoor && rightDoor)
        {
            Vector3 targetLeft = _isOpen ? _initialLeftPos - Vector3.right * openDistance : _initialLeftPos;
            Vector3 targetRight = _isOpen ? _initialRightPos + Vector3.right * openDistance : _initialRightPos;

            leftDoor.localPosition = Vector3.Lerp(leftDoor.localPosition, targetLeft, Time.deltaTime * speed);
            rightDoor.localPosition = Vector3.Lerp(rightDoor.localPosition, targetRight, Time.deltaTime * speed);
        }
    }

    /// <summary>
    /// Toggles the door state between open and closed.
    /// </summary>
    /// <param name="b">True to open the door, false to close it.</param>
    public void Toggle(bool b)
    {
        if (b) Open();
        else Close();
    }

    /// <summary>
    /// Sets the door state to open and plays the door sound.
    /// </summary>
    public void Open()
    {
        if (_isOpen) return;
        _isOpen = true;
        _soundSource?.PlayOneShot();
    }

    /// <summary>
    /// Sets the door state to closed and plays the door sound.
    /// </summary>
    public void Close()
    {
        if (!_isOpen) return;
        _isOpen = false;
        _soundSource?.PlayOneShot();
    }
}

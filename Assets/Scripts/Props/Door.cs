using UnityEngine;

/// <summary>
/// Manages a sliding door mechanism with left and right door panels.
/// Supports opening, closing, and toggling states with optional audio feedback.
/// </summary>
public class Door : MonoBehaviour
{
    /// <summary>
    /// The transform of the left door panel.
    /// </summary>
    public Transform leftDoor;

    /// <summary>
    /// The transform of the right door panel.
    /// </summary>
    public Transform rightDoor;
    
    /// <summary>
    /// The distance the doors slide open along their local X-axis.
    /// </summary>
    [Tooltip("Distance the doors slide open along the local X axis")]
    public float openDistance = 1.0f;

    /// <summary>
    /// The speed at which the doors open and close.
    /// </summary>
    public float speed = 5.0f;

    /// <summary>
    /// The initial local position of the left door panel.
    /// </summary>
    private Vector3 _initialLeftPos;

    /// <summary>
    /// The initial local position of the right door panel.
    /// </summary>
    private Vector3 _initialRightPos;

    /// <summary>
    /// Flag indicating whether the door is currently open.
    /// </summary>
    private bool _isOpen;

    /// <summary>
    /// The SoundSource component used to play door sound effects.
    /// </summary>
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

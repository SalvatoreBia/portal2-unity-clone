using UnityEngine;
using UnityEngine.Events;

public class LaserCatcher : MonoBehaviour
{
    [Header("Settings")]
    [Tooltip("Distance at which the laser catcher can detect a laser.")]
    [SerializeField] private float catchRadius = 0.3f;

    [Header("Events")]
    [Tooltip("Event invoked when the laser catcher becomes active.")]
    public UnityEvent OnActivated;

    [Tooltip("Event invoked when the laser catcher stops receiving a laser signal.")]
    public UnityEvent OnDeactivated;

    /// <summary>
    /// Gets the radius within which the catcher can detect a laser.
    /// </summary>
    public float CatchRadius => catchRadius;

    private bool _isActive = false;
    private bool _receivedSignalThisFrame = false;
    private SoundSource _soundSource;

    private void Awake()
    {
        _soundSource = GetComponent<SoundSource>();
    }

    private void LateUpdate()
    {
        // If the catcher was active but didn't receive a signal this frame, deactivate it.
        if (_isActive && !_receivedSignalThisFrame)
        {
            _isActive = false;
            OnDeactivated?.Invoke();
        }
        // Reset the signal flag for the next frame.
        _receivedSignalThisFrame = false;
    }

    /// <summary>
    /// Updates the state of the laser catcher based on input from a laser.
    /// Should be called every frame while a laser is hitting the catcher.
    /// </summary>
    /// <param name="isReceivingSignal">True if a laser is currently hitting the catcher.</param>
    public void SetActive(bool isReceivingSignal)
    {
        _receivedSignalThisFrame = isReceivingSignal;
        
        // If we are receiving a signal and weren't previously active, activate.
        if (isReceivingSignal && !_isActive)
        {
            _isActive = true;
            OnActivated?.Invoke();
            
            // Play activation sound if the SoundSource component is present.
            if (_soundSource != null)
            {
                _soundSource.PlayOneShot();
            }
        }
    }

    /// <summary>
    /// Checks if the laser catcher is currently active.
    /// </summary>
    /// <returns>True if active, false otherwise.</returns>
    public bool IsActive()
    {
        return _isActive;
    }
}

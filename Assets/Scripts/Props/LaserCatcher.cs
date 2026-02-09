using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Receives laser signals and triggers activation/deactivation events.
/// Works in conjunction with the LaserEmitter to detect valid laser hits.
/// </summary>
public class LaserCatcher : MonoBehaviour
{
    /// <summary>
    /// The radius within which the catcher can detect a laser hit.
    /// </summary>
    [Header("Settings")]
    [Tooltip("Distance at which the laser catcher can detect a laser.")]
    [SerializeField] private float catchRadius = 0.3f;

    /// <summary>
    /// Event invoked when the laser catcher becomes active.
    /// </summary>
    [Header("Events")]
    [Tooltip("Event invoked when the laser catcher becomes active.")]
    public UnityEvent OnActivated;

    /// <summary>
    /// Event invoked when the laser catcher stops receiving a laser signal.
    /// </summary>
    [Tooltip("Event invoked when the laser catcher stops receiving a laser signal.")]
    public UnityEvent OnDeactivated;

    /// <summary>
    /// Gets the radius within which the catcher can detect a laser.
    /// </summary>
    public float CatchRadius => catchRadius;

    /// <summary>
    /// Flag indicating if the catcher is currently active.
    /// </summary>
    private bool _isActive = false;

    /// <summary>
    /// Flag indicating if a signal was received in the current frame.
    /// </summary>
    private bool _receivedSignalThisFrame = false;

    /// <summary>
    /// The SoundSource component used for activation audio.
    /// </summary>
    private SoundSource _soundSource;

    /// <summary>
    /// Initializes the component and gets the SoundSource.
    /// </summary>
    private void Awake()
    {
        _soundSource = GetComponent<SoundSource>();
    }

    /// <summary>
    /// Monitors the signal state and triggers deactivation if no signal was received this frame.
    /// </summary>
    private void LateUpdate()
    {
        if (_isActive && !_receivedSignalThisFrame)
        {
            _isActive = false;
            OnDeactivated?.Invoke();
        }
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
        
        if (isReceivingSignal && !_isActive)
        {
            _isActive = true;
            OnActivated?.Invoke();
            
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

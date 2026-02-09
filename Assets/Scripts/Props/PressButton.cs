using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Manages a pressure button that reacts to the presence of physical objects like cubes or the player.
/// Requires an Animator to handle press and release animations.
/// </summary>
[RequireComponent(typeof(Animator))]
public class PressureButton : MonoBehaviour
{
    /// <summary>
    /// The collider that acts as a trigger for the pressure button.
    /// </summary>
    [Header("Settings")]
    [Tooltip("The collider that acts as a trigger for the button.")]
    [SerializeField] private Collider plateTrigger;
    
    /// <summary>
    /// Event invoked when the button is pressed down.
    /// </summary>
    [Header("Events")] 
    public UnityEvent OnPressed;

    /// <summary>
    /// Event invoked when the button is released.
    /// </summary>
    public UnityEvent OnReleased;

    /// <summary>
    /// The SoundSource component used for the button sound effects.
    /// </summary>
    [Header("Audio")]
    [SerializeField] private SoundSource _soundSource;

    /// <summary>
    /// The Animator component for the button's movement.
    /// </summary>
    private Animator _animator;

    /// <summary>
    /// A set of objects currently on the pressure plate that can activate it.
    /// </summary>
    private readonly HashSet<ActivatePress> _activeObjects = new HashSet<ActivatePress>();

    /// <summary>
    /// Flag indicating if the button is currently in the pressed state.
    /// </summary>
    private bool _isPressed;

    /// <summary>
    /// Initializes the component, sets up components, and initializes the trigger relay if needed.
    /// </summary>
    private void Awake()
    {
        _animator = GetComponent<Animator>();

        if (plateTrigger != null)
        {
            var relay = plateTrigger.gameObject.AddComponent<TriggerRelay>();
            relay.Init(this);
        }
    }

    /// <summary>
    /// Updates the button state based on the number of active objects currently on the plate.
    /// Triggers animation, sound, and the corresponding events if the state changes.
    /// </summary>
    private void UpdateState()
    {
        bool pressed = _activeObjects.Count > 0;

        if (_isPressed == pressed) return;

        _isPressed = pressed;
        _animator.SetBool("pressed", _isPressed);

        if (_isPressed)
            OnPressed?.Invoke();
        else
            OnReleased?.Invoke();

        _soundSource?.PlayOneShot();
    }

    /// <summary>
    /// Handles an object entering the trigger volume.
    /// Adds the object to the active list and updates the state.
    /// </summary>
    /// <param name="other">The collider that entered the trigger.</param>
    internal void OnColliderEnter(Collider other)
    {
        var activator = other.attachedRigidbody ? 
            other.attachedRigidbody.GetComponent<ActivatePress>() : 
            other.GetComponent<ActivatePress>();

        if (activator != null && _activeObjects.Add(activator))
        {
            UpdateState();
        }
    }

    /// <summary>
    /// Handles an object exiting the trigger volume.
    /// Removes the object from the active list and updates the state.
    /// </summary>
    /// <param name="other">The collider that exited the trigger.</param>
    internal void OnColliderExit(Collider other)
    {
        var activator = other.attachedRigidbody ? 
            other.attachedRigidbody.GetComponent<ActivatePress>() : 
            other.GetComponent<ActivatePress>();

        if (activator != null && _activeObjects.Remove(activator))
        {
            UpdateState();
        }
    }

    /// <summary>
    /// Internal helper component that relays trigger events back to the parent PressureButton.
    /// </summary>
    private class TriggerRelay : MonoBehaviour
    {
        /// <summary>
        /// The parent PressureButton to relay events to.
        /// </summary>
        private PressureButton _owner;

        /// <summary>
        /// Initializes the relay with a reference to the owner.
        /// </summary>
        /// <param name="owner">The parent PressureButton.</param>
        public void Init(PressureButton owner)
        {
            _owner = owner;
        }

        /// <summary>
        /// Relays the trigger entry event to the owner.
        /// </summary>
        /// <param name="other">The collider that entered the trigger.</param>
        private void OnTriggerEnter(Collider other) => _owner.OnColliderEnter(other);

        /// <summary>
        /// Relays the trigger exit event to the owner.
        /// </summary>
        /// <param name="other">The collider that exited the trigger.</param>
        private void OnTriggerExit(Collider other) => _owner.OnColliderExit(other);
    }
}
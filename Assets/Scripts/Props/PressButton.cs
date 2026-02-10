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
    [Header("Settings")]
    [Tooltip("The collider that acts as a trigger for the button.")]
    [SerializeField] private Collider plateTrigger;
    
    [Header("Events")] 
    public UnityEvent OnPressed;
    public UnityEvent OnReleased;

    [Header("Audio")]
    [SerializeField] private SoundSource _soundSource;

    private Animator _animator;
    private readonly HashSet<ActivatePress> _activeObjects = new HashSet<ActivatePress>();
    private bool _isPressed;

    private void Awake()
    {
        _animator = GetComponent<Animator>();

        if (plateTrigger != null)
        {
            var relay = plateTrigger.gameObject.AddComponent<TriggerRelay>();
            relay.Init(this);
        }
    }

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

    private class TriggerRelay : MonoBehaviour
    {
        private PressureButton _owner;

        public void Init(PressureButton owner)
        {
            _owner = owner;
        }

        private void OnTriggerEnter(Collider other) => _owner.OnColliderEnter(other);

        private void OnTriggerExit(Collider other) => _owner.OnColliderExit(other);
    }
}
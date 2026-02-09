using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Manages a pedestal button that can be pressed by the player.
/// Handles the press animation, cooldown, and triggers an event upon activation.
/// </summary>
[RequireComponent(typeof(Animator))]
public class PedestalButton : MonoBehaviour
{
    /// <summary>
    /// The Animator component used for the button press animation.
    /// </summary>
    private Animator anim;

    /// <summary>
    /// Flag indicating if the button is currently in cooldown mode.
    /// </summary>
    private bool inCooldown;

    /// <summary>
    /// The duration of the cooldown period after the button is pressed.
    /// </summary>
    private float cooldownTime = 1.5f;

    /// <summary>
    /// The remaining time in the current cooldown period.
    /// </summary>
    private float _currentCooldown;

    /// <summary>
    /// Event invoked when the button is successfully pressed.
    /// </summary>
    [Header("Events")] 
    public UnityEvent OnPressed;

    /// <summary>
    /// The SoundSource component used for the press sound effect.
    /// </summary>
    [Header("Audio")]
    [SerializeField] private SoundSource _pressSoundSource;

    /// <summary>
    /// Initializes the component and gets the Animator.
    /// </summary>
    void Awake()
    {
        anim = GetComponent<Animator>();
    }

    /// <summary>
    /// Updates the cooldown timer and resets the cooldown flag when complete.
    /// </summary>
    void Update()
    {
        if (inCooldown)
        {
            _currentCooldown -= Time.deltaTime;
            if (_currentCooldown <= 0)
            {
                inCooldown = false;
            }
        }
    }

    /// <summary>
    /// Initiates the button press sequence if not in cooldown.
    /// Triggers animation, sound, and the OnPressed event.
    /// </summary>
    public void Press()
    {
        if (inCooldown) return;

        anim.SetBool("held", true);

        OnPressed?.Invoke();
        _pressSoundSource?.PlayOneShot();

        inCooldown = true;
        _currentCooldown = cooldownTime;
    }

    /// <summary>
    /// Resets the 'held' animation parameter in LateUpdate if the button is in cooldown.
    /// </summary>
    void LateUpdate()
    {
        if (inCooldown)
        {
            anim.SetBool("held", false);
        }
    }
}
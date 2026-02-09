using UnityEngine;
using System.Collections;

/// <summary>
/// Manages the Aerial Faith Plate which launches the player and objects into the air.
/// Handles the launch physics, animation, and sound effects.
/// </summary>
[RequireComponent(typeof(Animator))]
[RequireComponent(typeof(SoundSource))]
public class FaithPlate : MonoBehaviour
{
    /// <summary>
    /// The collider trigger that detects when an object or player enters the faith plate's area.
    /// </summary>
    [Header("Configuration")]
    [SerializeField] private Collider triggerCollider;
    
    /// <summary>
    /// The upward force applied during launch.
    /// </summary>
    [Header("Launch Settings")]
    public float verticalForce = 15f;

    /// <summary>
    /// The forward force applied during launch.
    /// </summary>
    public float forwardForce = 20f;

    /// <summary>
    /// The Animator component for the faith plate's movement.
    /// </summary>
    private Animator _animator;

    /// <summary>
    /// The SoundSource component used to play the launch sound.
    /// </summary>
    private SoundSource _soundSource;

    /// <summary>
    /// Flag indicating if the faith plate is currently in cooldown mode to prevent rapid re-triggering.
    /// </summary>
    private bool _isCoolingDown = false;

    /// <summary>
    /// Initializes the component, sets up components, and initializes the trigger relay if needed.
    /// </summary>
    private void Awake()
    {
        _animator = GetComponent<Animator>();
        _soundSource = GetComponent<SoundSource>();

        if (triggerCollider != null && triggerCollider.gameObject != this.gameObject)
        {
            FaithPlateTrigger trigger = triggerCollider.gameObject.GetComponent<FaithPlateTrigger>();
            if (trigger == null)
            {
                trigger = triggerCollider.gameObject.AddComponent<FaithPlateTrigger>();
            }
            trigger.Initialize(this);
        }
    }

    /// <summary>
    /// Handles the entry of a collider into the faith plate's trigger zone.
    /// Splits handling between player and other objects.
    /// </summary>
    /// <param name="other">The collider that entered the trigger.</param>
    public void OnTriggerEnter(Collider other)
    {
        if (_isCoolingDown) return;

        if (other.CompareTag("Player"))
        {
            LaunchPlayer(other);
        }
        else 
        {
            LaunchObject(other);
        }
    }

    /// <summary>
    /// Handles the launch specific to the player, including input state management.
    /// </summary>
    /// <param name="player">The player's collider.</param>
    private void LaunchPlayer(Collider player)
    {
        Rigidbody rb = player.GetComponent<Rigidbody>();
        if (rb == null) return;

        FPSInput fpsInput = player.GetComponent<FPSInput>();
       
        StartCoroutine(CooldownRoutine());

        if (fpsInput != null)
        {
            fpsInput.SetLaunchedByFaithPlate(true);
        }

        PerformLaunch(rb, player.transform);
    }

    /// <summary>
    /// Handles the launch for non-player objects.
    /// </summary>
    /// <param name="obj">The character or object collider.</param>
    private void LaunchObject(Collider obj)
    {
        Rigidbody rb = obj.GetComponent<Rigidbody>();
        if (rb == null) return;

        StartCoroutine(CooldownRoutine());
        PerformLaunch(rb, obj.transform);
    }

    /// <summary>
    /// Core logic to apply launch force, reset velocity, and trigger animation/sound.
    /// </summary>
    /// <param name="rb">The Rigidbody of the object being launched.</param>
    /// <param name="objTransform">The Transform of the object being launched.</param>
    private void PerformLaunch(Rigidbody rb, Transform objTransform)
    {
        Vector3 launchForce = (transform.up * verticalForce) + (transform.forward * forwardForce);

        rb.linearVelocity = Vector3.zero;

        objTransform.position += Vector3.up * 0.3f;

        rb.AddForce(launchForce, ForceMode.VelocityChange);

        if (_animator != null)
        {
            _animator.SetBool("launch", true);
        }

        if (_soundSource != null)
        {
            _soundSource.PlayOneShot();
        }
    }

    /// <summary>
    /// Resets the launch animation parameter in LateUpdate.
    /// </summary>
    private void LateUpdate()
    {
        if (_animator != null)
        {
            _animator.SetBool("launch", false);
        }
    }

    /// <summary>
    /// Coroutine to handle the cooldown state after a launch.
    /// </summary>
    /// <returns>An IEnumerator for the coroutine.</returns>
    private IEnumerator CooldownRoutine()
    {
        _isCoolingDown = true;
        yield return new WaitForSeconds(0.5f);
        _isCoolingDown = false;
    }
}

/// <summary>
/// Helper component that relays OnTriggerEnter events back to the parent FaithPlate.
/// </summary>
public class FaithPlateTrigger : MonoBehaviour
{
    /// <summary>
    /// The parent FaithPlate to relay events to.
    /// </summary>
    private FaithPlate _parentPlate;

    /// <summary>
    /// Initializes the trigger with a reference to the parent faith plate.
    /// </summary>
    /// <param name="plate">The parent faith plate.</param>
    public void Initialize(FaithPlate plate)
    {
        _parentPlate = plate;
    }

    /// <summary>
    /// Relays the trigger entry event to the parent faith plate.
    /// </summary>
    /// <param name="other">The collider that entered the trigger.</param>
    private void OnTriggerEnter(Collider other)
    {
        if (_parentPlate != null)
        {
            _parentPlate.OnTriggerEnter(other);
        }
    }
}

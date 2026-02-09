using UnityEngine;

/// <summary>
/// A base component for any object that can pass through portals.
/// It delegates teleportation logic to an ITeleportStrategy (Player or Prop).
/// Manages clones, cooldowns, and portal lifecycle events.
/// </summary>
public class TeleportableObject : MonoBehaviour
{
    [Header("State")]
    /// <summary> True if this object belongs to the player. </summary>
    public bool isPlayer = false;
    /// <summary> True if this object is currently being carried by the player. </summary>
    public bool isHeld = false;

    /// <summary> Internal reference to the visual clone used during portal transitions. </summary>
    private GameObject _clone;
    /// <summary> Gets or sets the visual clone. Automatically destroys the old clone if replaced. </summary>
    public GameObject Clone
    {
        get => _clone;
        set
        {
            if (_clone != null && _clone != value)
            {
                Destroy(_clone);
            }
            _clone = value;
        }
    }

    /// <summary> The timestamp after which the next teleportation can occur. </summary>
    private float _nextTeleportTime = 0f;
    /// <summary> Minimum time between successive teleports. </summary>
    [SerializeField] private float _teleportCooldown = 0.1f;
    /// <summary> Distance threshold for crossing detection, specifically for the player. </summary>
    [SerializeField] private float _teleportGraceDistance = 0.2f;

    /// <summary> The encapsulated teleportation logic strategy. </summary>
    private ITeleportStrategy _strategy;

    /// <summary>
    /// Identifies the object type and instantiates the appropriate teleportation strategy.
    /// </summary>
    void Awake()
    {
        if (gameObject.CompareTag("Player") || gameObject.name == "Player")
        {
            isPlayer = true;
        }

        if (isPlayer)
        {
            if (_teleportGraceDistance == 0.3f) _teleportGraceDistance = 0.5f;
            _strategy = new PlayerTeleportStrategy(this, _teleportGraceDistance);
        }
        else
        {
            _strategy = new PropTeleportStrategy(this);
        }
    }
    
    /// <summary>
    /// Gets the next available teleport time.
    /// </summary>
    public float GetNextTeleportTime()
    {
        return _nextTeleportTime;
    }

    /// <summary>
    /// Delegates physics-related updates to the current strategy.
    /// </summary>
    void FixedUpdate()
    {
        _strategy?.FixedUpdate();
    }

    /// <summary>
    /// Delegates transformation-related updates to the current strategy.
    /// </summary>
    void LateUpdate()
    {
        _strategy?.LateUpdate();
    }

    /// <summary>
    /// Called when the object enters a portal's trigger.
    /// </summary>
    /// <param name="fromPortal">The portal being entered.</param>
    /// <param name="toPortal">The destination portal.</param>
    public void OnPortalEnter(GameObject fromPortal, GameObject toPortal)
    {
        _strategy?.OnPortalEnter(fromPortal, toPortal);
    }

    /// <summary>
    /// Called continuously while the object is within a portal's trigger.
    /// </summary>
    /// <param name="fromPortal">The portal being traversed.</param>
    /// <param name="toPortal">The destination portal.</param>
    public void OnPortalStay(GameObject fromPortal, GameObject toPortal)
    {
        _strategy?.OnPortalStay(fromPortal, toPortal);
    }

    /// <summary>
    /// Called when the object leaves a portal's trigger.
    /// </summary>
    public void OnPortalExit()
    {
        _strategy?.OnPortalExit();
    }

    /// <summary>
    /// Resets the teleport cooldown timer based on the current time.
    /// </summary>
    public void SetCooldown()
    {
        _nextTeleportTime = Time.time + _teleportCooldown;
    }

    /// <summary>
    /// Returns the currently active teleportation strategy.
    /// </summary>
    public ITeleportStrategy GetStrategy()
    {
        return _strategy;
    }
}

using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// This component is responsible for detecting objects entering the portal's aperture trigger.
/// It coordinates with the PortalLogic and the TeleportableObject to manage collision ignoring and the teleportation lifecycle.
/// </summary>
public class PortalTeleport : MonoBehaviour
{
    /// <summary> Reference to the main PortalLogic on the parent object. </summary>
    private PortalLogic _portalLogic;
    /// <summary> The trigger collider used to detect crossing objects. </summary>
    private BoxCollider _boxCollider;
    /// <summary> Cache of the last tilt value to avoid redundant collider adjustments. </summary>
    private float _lastTilt;

    /// <summary>
    /// Tracks which colliders had their wall collision disabled by THIS PortalTeleport trigger.
    /// Ensures OnTriggerExit only restores collision for colliders that were actually disabled here.
    /// </summary>
    private readonly HashSet<Collider> _wallCollisionDisabledByThis = new();

    /// <summary> Factor used to adjust the trigger width based on the portal's vertical tilt. </summary>
    private const float TRIGGER_SCALE_FACTOR_X = 0.1f;
    /// <summary> Factor used to adjust the trigger height based on the portal's vertical tilt. </summary>
    private const float TRIGGER_SCALE_FACTOR_Y = 0.1f;

    /// <summary>
    /// Initializes references to PortalLogic and the BoxCollider.
    /// </summary>
    void Start()
    {
        if (_portalLogic == null)
        {
            _portalLogic = GetComponentInParent<PortalLogic>();
        }

        TryGetComponent(out _boxCollider);
    }

    /// <summary>
    /// Dynamically adjusts the trigger size based on the portal's orientation.
    /// </summary>
    void Update()
    {
        if (_portalLogic != null)
        {
            AdjustTriggerSize();
        }
    }

    /// <summary>
    /// Updates the trigger collider size based on the portal's tilt to facilitate smoother entry.
    /// </summary>
    private void AdjustTriggerSize()
    {
        float tilt = _portalLogic.GetPortalTilt();
        if (Mathf.Abs(tilt - _lastTilt) > 0.01f)
        {
            _lastTilt = tilt;
            Vector3 newCenter = new(0f, 0f, _boxCollider.center.z);
            Vector3 oldSize = _boxCollider.size;
            _boxCollider.size = new Vector3(
                oldSize.x - (TRIGGER_SCALE_FACTOR_X * tilt),
                oldSize.y - (TRIGGER_SCALE_FACTOR_Y * tilt),
                oldSize.z
            );

            _boxCollider.center = newCenter;
        }
    }

    /// <summary>
    /// Manually initializes the component with a specific PortalLogic reference.
    /// </summary>
    public void Initialize(PortalLogic logic)
    {
        _portalLogic = logic;
        if (_portalLogic == null)
        {
             Debug.LogError("PortalTeleport: Initialized with null PortalLogic!");
        }
    }

    /// <summary>
    /// Gets the associated PortalLogic component.
    /// </summary>
    public PortalLogic GetPortalLogic()
    {
        return _portalLogic;
    }

    /// <summary>
    /// Validates if a GameObject is non-null and currently active in the hierarchy.
    /// </summary>
    private static bool IsValidGameObject(GameObject obj)
    {
        return obj != null && obj && obj.activeInHierarchy;
    }

    /// <summary>
    /// Checks if the portal is in a valid state for teleportation.
    /// </summary>
    private bool IsPortalValid()
    {
        return _portalLogic != null && _portalLogic && _portalLogic.gameObject.activeInHierarchy && _portalLogic.IsActive();
    }

    /// <summary>
    /// Called when an object enters the portal trigger. 
    /// Disables wall collisions and notifies the TeleportableObject.
    /// </summary>
    void OnTriggerEnter(Collider other)
    {
        if (!IsPortalValid()) return;
        
        if (other == null || !other || other.gameObject == null) return;
        if (other.gameObject.GetComponent<Rigidbody>() == null) return;

        TeleportableObject to = other.GetComponent<TeleportableObject>();
        if (to == null) return;
        
        GameObject otherPortal = _portalLogic.GetOtherPortal();
        if (!IsValidGameObject(otherPortal)) return;

        // Only disable wall collision if the object is inside the elliptical portal opening.
        // This prevents the glitch where approaching the portal edge from outside
        // causes the player to briefly fall through the wall.
        if (_portalLogic.IsInsidePortalOpening(other.transform.position))
        {
            _portalLogic.SetWallCollisionIgnored(other, true);
            _wallCollisionDisabledByThis.Add(other);
        }
        to.OnPortalEnter(_portalLogic.gameObject, otherPortal);
    }

    /// <summary>
    /// Continues to update the TeleportableObject's cross-portal tracking while inside the trigger.
    /// </summary>
    void OnTriggerStay(Collider other)
    {
        if (!IsPortalValid()) return;
        
        if (other == null || !other || other.gameObject == null) return;
        if (other.gameObject.GetComponent<Rigidbody>() == null) return;

        TeleportableObject to = other.GetComponent<TeleportableObject>();
        if (to == null) return;
        
        GameObject otherPortal = _portalLogic.GetOtherPortal();
        if (!IsValidGameObject(otherPortal))
        {
            to.OnPortalExit();
            return;
        }
        
        to.OnPortalStay(_portalLogic.gameObject, otherPortal);
    }

    /// <summary>
    /// Called when an object leaves the portal trigger. 
    /// Restores wall collisions and notifies the TeleportableObject.
    /// </summary>
    void OnTriggerExit(Collider other)
    {
        if (_portalLogic == null || !_portalLogic) return;
        if (other == null || !other || other.gameObject == null) return;
        if (other.gameObject.GetComponent<Rigidbody>() == null) return;

        TeleportableObject to = other.GetComponent<TeleportableObject>();
        if (to == null) return;

        // Only restore collision if THIS trigger actually disabled it
        if (_wallCollisionDisabledByThis.Remove(other))
        {
            _portalLogic.SetWallCollisionIgnored(other, false);
        }
        to.OnPortalExit();
    }
}
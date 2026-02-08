using UnityEngine;
using Unity.VisualScripting;
using System.Collections.Generic;
using System.Collections;

public class PortalTeleport : MonoBehaviour
{
    private PortalLogic _portalLogic;
    private BoxCollider _boxCollider;
    private float _lastTilt;

    // Ridotto ulteriormente per allargare il trigger e facilitare l'entrata in caduta
    private const float TRIGGER_SCALE_FACTOR_X = 0.1f; // Ridotto da 0.2f a 0.1f
    private const float TRIGGER_SCALE_FACTOR_Y = 0.1f; // Ridotto da 0.2f a 0.1f

    void Start()
    {
        if (_portalLogic == null)
        {
            _portalLogic = GetComponentInParent<PortalLogic>();
        }

        TryGetComponent(out _boxCollider);

        if (_portalLogic == null)
        {
            // Debug.LogError("PortalTeleport: Cannot find PortalLogic component in parents!", this);
            // Don't disable immediately, wait for manual initialization
        }
    }

    void Update()
    {
        AdjustTriggerSize();
    }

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

    public void Initialize(PortalLogic logic)
    {
        _portalLogic = logic;
        if (_portalLogic == null)
        {
             Debug.LogError("PortalTeleport: Initialized with null PortalLogic!", this);
        }
    }

    public PortalLogic GetPortalLogic()
    {
        return _portalLogic;
    }

    /// <summary>
    /// Helper statico per verificare se un GameObject è valido (non null, non distrutto, attivo).
    /// </summary>
    private static bool IsValidGameObject(GameObject obj)
    {
        if (obj == null) return false;
        try
        {
            if (!obj) return false;
            return obj.activeInHierarchy;
        }
        catch (System.Exception)
        {
            return false;
        }
    }

    private bool IsPortalValid()
    {
        if (_portalLogic == null) return false;
        
        try
        {
            if (!_portalLogic) return false;
            if (!_portalLogic.gameObject.activeInHierarchy) return false;
            return _portalLogic.IsActive();
        }
        catch (System.Exception)
        {
            return false;
        }
    }

    void OnTriggerEnter(Collider other)
    {
        if (!IsPortalValid()) return;
        
        try
        {
            if (other == null || !other || other.gameObject == null) return;
            if (other.gameObject.GetComponent<Rigidbody>() == null) return;
            TeleportableObject to = other.GetComponent<TeleportableObject>();
            if (to == null) return;
            
            GameObject otherPortal = _portalLogic.GetOtherPortal();
            if (!IsValidGameObject(otherPortal)) return;

            _portalLogic.SetWallCollisionIgnored(other, true);
            
            to.OnPortalEnter(_portalLogic.gameObject, otherPortal);
        }
        catch (System.Exception) { }
    }


    void OnTriggerStay(Collider other)
    {
        if (!IsPortalValid()) return;
        
        try
        {
            if (other == null || !other || other.gameObject == null) return;
            if (other.gameObject.GetComponent<Rigidbody>() == null) return;
            TeleportableObject to = other.GetComponent<TeleportableObject>();
            if (to == null) return;
            
            GameObject otherPortal = _portalLogic.GetOtherPortal();
            if (!IsValidGameObject(otherPortal))
            {
                // Other portal was destroyed/replaced - force exit
                to.OnPortalExit();
                return;
            }
            
            to.OnPortalStay(_portalLogic.gameObject, otherPortal);
        }
        catch (System.Exception) { }
    }

    void OnTriggerExit(Collider other)
    {
        try
        {
            if (_portalLogic == null || !_portalLogic) return;
            if (other == null || !other || other.gameObject == null) return;
            if (other.gameObject.GetComponent<Rigidbody>() == null) return;
            TeleportableObject to = other.GetComponent<TeleportableObject>();
            if (to == null) return;
            _portalLogic.SetWallCollisionIgnored(other, false);
            to.OnPortalExit();
        }
        catch (System.Exception) { }
    }

}
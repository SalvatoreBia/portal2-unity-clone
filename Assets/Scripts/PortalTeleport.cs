using UnityEngine;
using Unity.VisualScripting;
using System.Collections.Generic;
using System.Collections;

public class PortalTeleport : MonoBehaviour
{
    private PortalLogic _portalLogic;

    void Start()
    {
        if (_portalLogic == null)
        {
            _portalLogic = GetComponentInParent<PortalLogic>();
        }

        if (_portalLogic == null)
        {
            // Debug.LogError("PortalTeleport: Cannot find PortalLogic component in parents!", this);
            // Don't disable immediately, wait for manual initialization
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

    private bool IsPortalValid()
    {
        // Check if _portalLogic reference is valid (not null and not destroyed)
        if (_portalLogic == null) return false;
        
        // Unity-specific: destroyed objects compare equal to null but may not be literally null
        // Using implicit bool conversion catches both cases
        if (!_portalLogic) return false;
        
        // Check if the portal's gameObject is still active
        if (!_portalLogic.gameObject.activeInHierarchy) return false;
        
        return _portalLogic.IsActive();
    }

    void OnTriggerEnter(Collider other)
    {
        if (!IsPortalValid()) return;
        if (other == null || other.gameObject == null) return;
        if (other.gameObject.GetComponent<Rigidbody>() == null) return;
        TeleportableObject to = other.GetComponent<TeleportableObject>();
        if (to == null) return;
        
        GameObject otherPortal = _portalLogic.GetOtherPortal();
        if (otherPortal == null || !otherPortal.activeInHierarchy) return;
        
        to.OnPortalEnter(_portalLogic.gameObject, otherPortal);
    }


    void OnTriggerStay(Collider other)
    {
        if (!IsPortalValid()) return;
        if (other == null || other.gameObject == null) return;
        if (other.gameObject.GetComponent<Rigidbody>() == null) return;
        TeleportableObject to = other.GetComponent<TeleportableObject>();
        if (to == null) return;
        
        GameObject otherPortal = _portalLogic.GetOtherPortal();
        if (otherPortal == null || !otherPortal.activeInHierarchy)
        {
            // Other portal was destroyed/replaced - force exit
            to.OnPortalExit();
            return;
        }
        
        to.OnPortalStay(_portalLogic.gameObject, otherPortal);
    }

    void OnTriggerExit(Collider other)
    {
        if (_portalLogic == null || !_portalLogic) return; // Skip active check for exit
        if (other == null || other.gameObject == null) return;
        if (other.gameObject.GetComponent<Rigidbody>() == null) return;
        TeleportableObject to = other.GetComponent<TeleportableObject>();
        if (to == null) return;
        to.OnPortalExit();
    }
}
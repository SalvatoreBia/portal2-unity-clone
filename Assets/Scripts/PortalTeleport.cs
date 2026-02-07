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
            to.OnPortalExit();
        }
        catch (System.Exception) { }
    }
}
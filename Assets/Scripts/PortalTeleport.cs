using UnityEngine;
using Unity.VisualScripting;
using System.Collections.Generic;
using System.Collections;

public class PortalTeleport : MonoBehaviour
{
    private PortalLogic _portalLogic;
    private HashSet<TeleportableObject> _travelersInTrigger = new HashSet<TeleportableObject>();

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

    void OnTriggerEnter(Collider other)
    {
        if (_portalLogic == null || !_portalLogic.IsActive()) return;
        if (other.gameObject.GetComponent<Rigidbody>() == null) return;
        TeleportableObject to = other.GetComponent<TeleportableObject>();
        if (to == null) return;
        _travelersInTrigger.Add(to);
        to.OnPortalEnter(_portalLogic.gameObject, _portalLogic.GetOtherPortal());
    }


    void OnTriggerStay(Collider other)
    {
        if (_portalLogic == null || !_portalLogic.IsActive()) return;
        if (other.gameObject.GetComponent<Rigidbody>() == null) return;
        TeleportableObject to = other.GetComponent<TeleportableObject>();
        if (to == null) return;
        if (!_travelersInTrigger.Contains(to)) _travelersInTrigger.Add(to);
        to.OnPortalStay(_portalLogic.gameObject, _portalLogic.GetOtherPortal());
    }

    void OnTriggerExit(Collider other)
    {
        if (_portalLogic == null || !_portalLogic.IsActive()) return;
        if (other.gameObject.GetComponent<Rigidbody>() == null) return;
        TeleportableObject to = other.GetComponent<TeleportableObject>();
        if (to == null) return;
        _travelersInTrigger.Remove(to);
        to.OnPortalExit();
    }

    void OnDestroy()
    {
        // Quando il portale viene distrutto (es. risparato altrove), Unity NON chiama
        // OnTriggerExit. Forziamo l'uscita di tutti i traveler ancora nel trigger.
        foreach (var to in _travelersInTrigger)
        {
            if (to != null)
            {
                to.OnPortalExit();
            }
        }
        _travelersInTrigger.Clear();
    }
}
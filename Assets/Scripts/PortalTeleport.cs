using UnityEngine;
using Unity.VisualScripting;
using System.Collections.Generic;
using System.Collections;

public class PortalTeleport : MonoBehaviour
{
    private PortalLogic _portalLogic;

    void Start()
    {
        _portalLogic = GetComponentInParent<PortalLogic>();

        if (_portalLogic == null)
        {
            Debug.LogError("PortalTeleport: Cannot find PortalLogic component in parents!", this);
            enabled = false;
        }
    }

    void OnTriggerEnter(Collider other)
    {
        if (!_portalLogic.IsActive()) return;
        if (other.gameObject.GetComponent<Rigidbody>() == null) return;
        TeleportableObject to = other.GetComponent<TeleportableObject>();
        if (to == null) return;
        to.OnPortalEnter(_portalLogic.gameObject, _portalLogic.GetOtherPortal());
    }


    void OnTriggerStay(Collider other)
    {
        if (!_portalLogic.IsActive()) return;
        if (other.gameObject.GetComponent<Rigidbody>() == null) return;
        TeleportableObject to = other.GetComponent<TeleportableObject>();
        if (to == null) return;
        to.OnPortalStay(_portalLogic.gameObject, _portalLogic.GetOtherPortal());
    }

    void OnTriggerExit(Collider other)
    {
        if (!_portalLogic.IsActive()) return;
        if (other.gameObject.GetComponent<Rigidbody>() == null) return;
        TeleportableObject to = other.GetComponent<TeleportableObject>();
        if (to == null) return;
        to.OnPortalExit();
    }
}
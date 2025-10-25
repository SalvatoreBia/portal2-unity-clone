using UnityEngine;
using Unity.VisualScripting;

public class PortalTeleport : MonoBehaviour
{
    private float _teleportCooldown = 0.0002f;
    private float _nextTeleportTime = 0f;

    private PortalLogic _portalLogic;
    private GameObject _parentPortal;

    void Start()
    {
        _parentPortal = transform.root.gameObject; 
        _portalLogic = GetComponentInParent<PortalLogic>();
        
        if (_portalLogic == null)
        {
            Debug.LogError("PortalTeleport: Cannot find PortalLogic component in parents!", this);
            enabled = false;
        }
    }

    void OnTriggerEnter(Collider other)
    {
        if (other is not SphereCollider) 
        {
            return;
        }
        if (Time.time < _nextTeleportTime) return;

        if (!_portalLogic.IsActive()) return; 

        GameObject objectToTeleport = other.gameObject;

        if (objectToTeleport.GetComponent<Rigidbody>() == null) return;

        GameObject otherPortal = _portalLogic.GetOtherPortal();

        if (otherPortal == null)
        {
            Debug.LogWarning("Portal is not linked to another portal.", this);
            return;
        }

        Teleport(objectToTeleport, otherPortal);

        _nextTeleportTime = Time.time + _teleportCooldown;
    }

    private void Teleport(GameObject objectToTeleport, GameObject toPortal)
    {
        
        GameObject fromPortal = _portalLogic.gameObject; 
        
        Rigidbody rb = objectToTeleport.GetComponent<Rigidbody>();
        if (rb == null) return; 
        
        Quaternion src = Quaternion.LookRotation(-fromPortal.transform.forward, fromPortal.transform.up);
        Quaternion dst = Quaternion.LookRotation(toPortal.transform.forward, toPortal.transform.up);
        Quaternion delta = dst * Quaternion.Inverse(src);

        Vector3 localPosition = fromPortal.transform.InverseTransformPoint(objectToTeleport.transform.position);
        
        const float epsilon = 0.4f; // Aumentato per evitare compenetrazioni
        localPosition = new Vector3(
            -localPosition.x, 
            localPosition.y,  
            -localPosition.z + epsilon 
        );
        
        Vector3 newPosition = toPortal.transform.TransformPoint(localPosition);
        
        Quaternion newRotation = delta * objectToTeleport.transform.rotation;
        
        Vector3 eulerRotation = newRotation.eulerAngles;
        eulerRotation.x = 0;
        eulerRotation.z = 0;
        newRotation = Quaternion.Euler(eulerRotation);
        
        objectToTeleport.transform.SetPositionAndRotation(newPosition, newRotation);
        Physics.SyncTransforms();
        
        rb.linearVelocity = delta * rb.linearVelocity;
        rb.angularVelocity = delta * rb.angularVelocity;
    }
}
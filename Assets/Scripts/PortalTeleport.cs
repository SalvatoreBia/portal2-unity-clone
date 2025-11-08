using UnityEngine;
using Unity.VisualScripting;
using System.Collections.Generic;

public class PortalTeleport : MonoBehaviour
{
    [SerializeField] private float _teleportCooldown = 0.1f;  
    [SerializeField] private float _teleportGraceDistance = 0.3f; 

    private float _nextTeleportTime = 0f;
    private PortalLogic _portalLogic;
    private GameObject _parentPortal;

    private GameObject _player;
    private Vector3 _lastPlayerPosition;

    static private List<(GameObject, GameObject)> _duplicated;

    void Start()
    {
        _parentPortal = transform.root.gameObject;
        _portalLogic = GetComponentInParent<PortalLogic>();

        if (_portalLogic == null)
        {
            Debug.LogError("PortalTeleport: Cannot find PortalLogic component in parents!", this);
            enabled = false;
        }

        _duplicated = new List<(GameObject, GameObject)>();
    }

    void LateUpdate()
    {
        if (_player == null) return;
        _lastPlayerPosition = _player.transform.position;
    }

    void OnTriggerStay(Collider other)
    {
        if (Time.time < _nextTeleportTime) return;
        if (!_portalLogic.IsActive()) return;
        if (other.gameObject.GetComponent<Rigidbody>() == null) return;

        if (other.gameObject == _player)
        {
            Vector3 localPosNow = transform.InverseTransformPoint(_player.transform.position);
            Vector3 localPosLast = transform.InverseTransformPoint(_lastPlayerPosition);

            float currentPlayerDot = localPosNow.z;
            float lastPlayerDot = localPosLast.z;

            if (currentPlayerDot < _teleportGraceDistance && lastPlayerDot >= _teleportGraceDistance)
            {
                GameObject otherPortal = _portalLogic.GetOtherPortal();
                if (otherPortal == null) return;

                Teleport(_player, otherPortal);

                PortalTeleport otherPortalTeleporter = otherPortal.GetComponentInChildren<PortalTeleport>();
                if (otherPortalTeleporter != null)
                {
                    otherPortalTeleporter.SetCooldown();
                }
            }
        }
        else
        {
            var isAlreadyDup = _duplicated.Find(p => p.Item2 == other.gameObject);
            if (isAlreadyDup != default) return;

            Physics.IgnoreCollision(other.gameObject.GetComponent<Collider>(), GetParentCollider(transform, 2));
            Physics.IgnoreCollision(other.gameObject.GetComponent<Collider>(), GetParentCollider(_portalLogic.GetOtherPortal().transform, 1));

            TeleportObject(other.gameObject, _portalLogic.GetOtherPortal());
        }

    }
    
    void OnTriggerExit(Collider other)
    {
        Rigidbody rb = other.gameObject.GetComponent<Rigidbody>();
        if (other.gameObject != _player && rb != null)
        {
            var tuple = _duplicated.Find(p => p.Item1 == other.gameObject);
            if (tuple != default)
            {
                GameObject clone = tuple.Item2;
                _duplicated.Remove(tuple);

                Destroy(clone);
            }
        }
    }

    // the telport mechanics changes for plain objects:
    // while the object is making contact with the portal surface,
    // we should make a duplicate of the same object
    // (without collider or rigidbody attached) on the other side,
    // with exact same position and rotation with respect to the entrance portal
    // after
    private void TeleportObject(GameObject objectToTeleport, GameObject toPortal)
    {
        // add entry to the list of duplicated object
        // if it dont exist
        var exists = _duplicated.Find(p => p.Item1 == objectToTeleport);
        var isAlreadyDup = _duplicated.Find(p => p.Item2 == objectToTeleport);
        if (isAlreadyDup != default) return;

        GameObject clone;
        if (exists == default)
        {
            clone = Instantiate(objectToTeleport);
            clone.name = objectToTeleport.name + "_";
            Rigidbody cloneRb = clone.GetComponent<Rigidbody>();
            if (cloneRb != null)
            {
                // cloneRb.isKinematic = true;
            }

            clone.GetComponent<Collider>().enabled = false;
            Collider[] colliders = clone.GetComponentsInChildren<Collider>();
            foreach (Collider col in colliders)
            {
                col.enabled = false;
            }

            _duplicated.Add((objectToTeleport, clone));
        }
        else
        {
            clone = exists.Item2;
        }

        GameObject fromPortal = _portalLogic.gameObject;
        Vector3 localPosition = fromPortal.transform.InverseTransformPoint(objectToTeleport.transform.position);

        Quaternion src = Quaternion.LookRotation(-fromPortal.transform.forward, fromPortal.transform.up);
        Quaternion dst = Quaternion.LookRotation(toPortal.transform.forward, toPortal.transform.up);
        Quaternion delta = dst * Quaternion.Inverse(src);

        Vector3 transformedLocalPos = new Vector3(
            -localPosition.x,
            localPosition.y,
            -localPosition.z
        );

        Vector3 newPos = toPortal.transform.TransformPoint(transformedLocalPos);
        Quaternion newRotation = delta * objectToTeleport.transform.rotation;

        clone.transform.SetPositionAndRotation(newPos, newRotation);

        if (localPosition.z < 0f && exists != default)
        {
            Collider[] colliders = clone.GetComponentsInChildren<Collider>();
            foreach (Collider col in colliders)
            {
                col.enabled = true;
            }

            Rigidbody cloneRb = clone.GetComponent<Rigidbody>();
            if (cloneRb != null)
            {
                cloneRb.isKinematic = false;
                Rigidbody originalRb = objectToTeleport.GetComponent<Rigidbody>();
                if (originalRb != null)
                {
                    cloneRb.linearVelocity = delta * originalRb.linearVelocity;
                    cloneRb.angularVelocity = delta * originalRb.angularVelocity;
                }
            }

            Destroy(objectToTeleport);
            _duplicated.Remove(exists);
        }
    }

    /*
    private void Teleport(GameObject objectToTeleport, GameObject toPortal)
    {
        GameObject fromPortal = _portalLogic.gameObject;

        Rigidbody rb = objectToTeleport.GetComponent<Rigidbody>();
        if (rb == null) return;

        Quaternion src = Quaternion.LookRotation(-fromPortal.transform.forward, fromPortal.transform.up);
        Quaternion dst = Quaternion.LookRotation(toPortal.transform.forward, toPortal.transform.up);
        Quaternion delta = dst * Quaternion.Inverse(src);

        Vector3 localPosition = fromPortal.transform.InverseTransformPoint(objectToTeleport.transform.position);

        const float epsilon = 0.05f; 
        localPosition = new Vector3(
            -localPosition.x,
            localPosition.y,
            -localPosition.z + epsilon
        );

        Vector3 newPosition = toPortal.transform.TransformPoint(localPosition);
        Quaternion newRotation = delta * objectToTeleport.transform.rotation;
        
        objectToTeleport.transform.SetPositionAndRotation(newPosition, newRotation);
        Physics.SyncTransforms();

        rb.linearVelocity = delta * rb.linearVelocity;
        rb.angularVelocity = delta * rb.angularVelocity;
    }
    */

    private void Teleport(GameObject player, GameObject destPortal)
    {
        GameObject srcPortal = _portalLogic.gameObject;

        Quaternion destFlip = Quaternion.AngleAxis(180, destPortal.transform.up);

        Quaternion relativeRotation = Quaternion.Inverse(srcPortal.transform.rotation) * player.transform.rotation;

        Quaternion rotation = destPortal.transform.rotation * destFlip * relativeRotation;


        Vector3 localPosition = srcPortal.transform.InverseTransformPoint()

        const float epsilon = 0.05f; 
        localPosition = new Vector3(
            -localPosition.x,
            localPosition.y,
            -localPosition.z + epsilon
        );
    }
    
    public void SetPlayer(GameObject obj)
    {
        _player = obj;
        if (obj != null)
        {
            _lastPlayerPosition = obj.transform.position;
        }
    }

    public void SetCooldown()
    {
        _nextTeleportTime = Time.time + _teleportCooldown;
    }

    Collider GetParentCollider(Transform t, int levels)
    {
        for (int i = 0; i < levels; i++)
        {
            t = t.parent;
        }

        return t.GetComponent<Collider>();
    }
}
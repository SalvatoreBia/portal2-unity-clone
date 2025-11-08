using UnityEngine;
using Unity.VisualScripting;
using System.Collections.Generic;
using System.Collections;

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

    private Vector3 _oldLinearVelocity;
    private Vector3 _oldAngularVelocity;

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

                Rigidbody rb = _player.GetComponent<Rigidbody>();
                _oldLinearVelocity = rb.linearVelocity;
                _oldAngularVelocity = rb.angularVelocity;

                StartCoroutine(Teleport(_player, otherPortal));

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
            clone.GetComponent<Collider>().enabled = true;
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

    private IEnumerator Teleport(GameObject player, GameObject destPortal)
    {

        GameObject srcPortal = _portalLogic.gameObject;
        Rigidbody rb = player.GetComponent<Rigidbody>();
        Debug.Log(rb.linearVelocity);

        Quaternion srcRotation = srcPortal.transform.rotation;
        Quaternion destRotation = destPortal.transform.rotation;
        
        // 180 degree rotation with respect to y axis
        // because when we exit from a portal, we should exit
        // from the surface
        Quaternion flip = Quaternion.AngleAxis(180.0f, destPortal.transform.up);
        
        Quaternion delta = destRotation * flip * Quaternion.Inverse(srcRotation);

        Quaternion physicallyCorrectRotation = delta * player.transform.rotation;

        Vector3 targetPosition = srcPortal.transform.InverseTransformPoint(player.transform.position);

        // Usa un offset Z fisso e positivo per spingere il giocatore FUORI dal portale
        const float exitOffset = 0.1f; 
        targetPosition = new Vector3(
            -targetPosition.x,
            targetPosition.y,
            exitOffset
        );

        targetPosition = destPortal.transform.TransformPoint(targetPosition);

        player.transform.SetPositionAndRotation(targetPosition, physicallyCorrectRotation);
        Physics.SyncTransforms();

        rb.linearVelocity = delta * _oldLinearVelocity;   // rb.linearVelocity;
        rb.angularVelocity = delta * _oldAngularVelocity; // rb.angularVelocity;

        float currentSpeed = rb.linearVelocity.magnitude;
        if (currentSpeed > 15.0f)
        {
            rb.linearVelocity *= 0.85f;
        }
        else if (currentSpeed > 5.0f)
        {
            rb.linearVelocity *= 0.95f;
        }
        
        Vector3 destPortalForward = destPortal.transform.forward; 
        float upDot = Vector3.Dot(destPortalForward, Vector3.up);
        
        if (upDot > 0.7f)
        {
            float currentUpwardSpeed = rb.linearVelocity.y;
            
            if (currentUpwardSpeed < 2.0f)
            {
                Vector3 adjustedVelocity = rb.linearVelocity;
                adjustedVelocity.y = 4.0f;
                rb.linearVelocity = adjustedVelocity;
            }
        }

        // Limita la velocità massima
        const float maxSpeed = 20.0f;
        if (rb.linearVelocity.magnitude > maxSpeed)
        {
            //rb.linearVelocity = rb.linearVelocity.normalized * maxSpeed;
        }
        
        Vector3 transformedForward = physicallyCorrectRotation * Vector3.forward;
        Vector3 projectedForward = Vector3.ProjectOnPlane(transformedForward, Vector3.up).normalized;
        
        if (projectedForward.sqrMagnitude < 0.01f)
        {
            Vector3 transformedRight = physicallyCorrectRotation * Vector3.right;
            projectedForward = Vector3.ProjectOnPlane(transformedRight, Vector3.up).normalized;
        }
        
        Quaternion gravityAlignedRotation = Quaternion.LookRotation(projectedForward, Vector3.up);

        float angleDifference = Quaternion.Angle(physicallyCorrectRotation, gravityAlignedRotation);
        
        if (angleDifference > 5.0f)
        {
            float alignDuration = 0.3f;
            float timer = 0.0f;

            Quaternion startRotation = physicallyCorrectRotation; 

            while (timer < alignDuration)
            {
                float t = timer / alignDuration;
                t = t * t * (3f - 2f * t);

                player.transform.rotation = Quaternion.Slerp(startRotation, gravityAlignedRotation, t);

                timer += Time.deltaTime;
                
                yield return null; 
            }
        }

        player.transform.rotation = gravityAlignedRotation;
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
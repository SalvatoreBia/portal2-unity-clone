using Unity.VisualScripting;
using UnityEngine;

[RequireComponent(typeof(PortalShooting))]
public class PortalTeleport : MonoBehaviour
{
    private PortalShooting _shooting;
    private float _teleportCooldown = 0.2f;
    private float _nextTeleportTime = 0f;

    void OnTriggerEnter(Collider other)
    {
        if (Time.time < _nextTeleportTime) return;
        if (!other.CompareTag("PortalSurface")) return;

        GameObject from = other.transform.parent.parent.GameObject();

        if (from == null)
        {
            Debug.Log("from is null");
            return;
        }
        GameObject to = from.GetComponent<PortalLogic>().GetOtherPortal();

        if (to == null)
        {
            Debug.Log("to is null");
            return;
        }
        Teleport(from, to);
        _nextTeleportTime = Time.time + _teleportCooldown;
    }

    void Teleport(GameObject from, GameObject to)
    {
        Quaternion src = Quaternion.LookRotation(-from.transform.forward, from.transform.up);
        Quaternion dst = Quaternion.LookRotation(to.transform.forward, to.transform.up);
        Quaternion delta = dst * Quaternion.Inverse(src);

        float radius = 0.5f;

        Vector3 newPosition = to.transform.position + to.transform.forward * (radius + 0.2f);
        Quaternion newRotation = delta * transform.rotation;

        Vector3 eulerRotation = newRotation.eulerAngles;
        eulerRotation.x = 0;
        eulerRotation.z = 0;
        newRotation = Quaternion.Euler(eulerRotation);

        transform.SetPositionAndRotation(newPosition, newRotation);
        Physics.SyncTransforms();

        var rb = GetComponent<Rigidbody>();
        if (rb)
        {
            rb.linearVelocity = delta * rb.linearVelocity;
            rb.angularVelocity = delta * rb.angularVelocity;
        }
    }

    private Transform GetParentWithTag(Transform child, string tag)
    {
        Transform parent = child.parent;

        while (parent != null)
        {
            if (parent.CompareTag(tag)) return parent;
            parent = parent.parent;
        }

        return null;
    }
}

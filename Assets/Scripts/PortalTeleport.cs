using Unity.VisualScripting;
using UnityEngine;

[RequireComponent(typeof(PortalShooting))]
public class PortalTeleport : MonoBehaviour
{
    private PortalShooting _shooting;
    private GameObject _bluePortal;
    private GameObject _orangePortal;
    private float _teleportCooldown = 0.2f;
    private float _nextTeleportTime = 0f;

    void Start()
    {
        _shooting = GetComponent<PortalShooting>();
        _bluePortal = _shooting.GetPortal("blue");
        _orangePortal = _shooting.GetPortal("orange");
    }

    void OnTriggerEnter(Collider other)
    {
        if (Time.time < _nextTeleportTime) return;
        if (!other.CompareTag("PortalSurface")) return;

        Transform portalTransform = GetParentWithTag(other.transform, "BluePortalTag")
                        ?? GetParentWithTag(other.transform, "OrangePortalTag");

        if (portalTransform == null) return;

        GameObject portal = portalTransform.gameObject;

        _bluePortal = _shooting.GetPortal("blue");
        _orangePortal = _shooting.GetPortal("orange");
        if (portal.CompareTag("BluePortalTag"))
        {
            Teleport(_bluePortal, _orangePortal);
            _nextTeleportTime = Time.time + _teleportCooldown;
        }
        else if (portal.CompareTag("OrangePortalTag"))
        {
            Teleport(_orangePortal, _bluePortal);
            _nextTeleportTime = Time.time + _teleportCooldown;
        }
    }

    void Teleport(GameObject from, GameObject to)
    {
        Quaternion src = Quaternion.LookRotation(-from.transform.forward, from.transform.up);
        Quaternion dst = Quaternion.LookRotation(to.transform.forward, to.transform.up);
        Quaternion delta = dst * Quaternion.Inverse(src);

        float radius = 0.5f;
        var cc = GetComponent<CharacterController>();
        if (cc) radius = cc.radius;

        Vector3 newPosition = to.transform.position + to.transform.forward * (radius + 0.2f);
        Quaternion newRotation = delta * transform.rotation;

        Vector3 eulerRotation = newRotation.eulerAngles;
        eulerRotation.x = 0;
        eulerRotation.z = 0;
        newRotation = Quaternion.Euler(eulerRotation);

        if (cc && cc.enabled)
        {
            cc.enabled = false;
            transform.SetPositionAndRotation(newPosition, newRotation);
            Physics.SyncTransforms();
            cc.enabled = true;
        }
        else
        {
            transform.SetPositionAndRotation(newPosition, newRotation);
            Physics.SyncTransforms();
        }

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

using Unity.VisualScripting;
using UnityEngine;


[RequireComponent(typeof(PortalShooting))]
public class PortalTeleport : MonoBehaviour
{
    private PortalShooting _shooting;
    private GameObject _bluePortal;
    private GameObject _orangePortal;

    void Start()
    {
        _shooting = GetComponent<PortalShooting>();
        _bluePortal = _shooting.GetPortal("blue");
        _orangePortal = _shooting.GetPortal("orange");
    }

    void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("PortalSurface")) return;

        GameObject portal = other.transform.root.gameObject;

        _bluePortal = _shooting.GetPortal("blue");
        _orangePortal = _shooting.GetPortal("orange");
        if (portal.CompareTag("BluePortalTag"))
        {
            Teleport(_bluePortal, _orangePortal);
        }
        else if (portal.CompareTag("OrangePortalTag"))
        {
            Teleport(_orangePortal, _bluePortal);
        }
    }

    
    void Teleport(GameObject from, GameObject to)
    {
        Vector3 gFrom = from.transform.TransformDirection(new Vector3(0f, 0f, -1f));
        Vector3 gTo = to.transform.TransformDirection(new Vector3(0f, 0f, 1f));
        float angle = Vector3.Angle(gFrom, gTo);

        Vector3 newPosition = to.transform.TransformPoint(new Vector3(0f, 0f, 1.5f));

        transform.position = newPosition;
        transform.Rotate(0f, angle, 0f);
    }
}

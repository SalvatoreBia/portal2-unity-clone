using System;
using UnityEngine;

public class PortalShooting : MonoBehaviour
{
    [SerializeField] private GameObject _portalPrefab;

    [Header("Placement")]
    [SerializeField] private float surfaceOffset = 0.1f;
    [SerializeField] private LayerMask hitMask = ~0;
    [SerializeField] private float portalHeight = 3.0f;
    [SerializeField] private float portalDepth = 0.2f;

    [SerializeField] private Material _blueMaterial;
    [SerializeField] private Material _orangeMaterial;
    

    private Camera _camera;
    private GameObject _bluePortal;
    private GameObject _orangePortal;

    void Start()
    {
        _camera = GetComponentInChildren<Camera>();
        _bluePortal = _orangePortal = null;
    }

    void Update()
    {
        // 0 is for left mouse button, 1 is for right
        if (Input.GetMouseButtonDown(0))
        {
            TryPlace(ref _bluePortal, _portalPrefab);
            try
            {
                _bluePortal.GetComponent<PortalLogic>().AssignColor(_blueMaterial);
            }
            catch (Exception)
            {
                
            }
        }
        else if (Input.GetMouseButtonDown(1))
        {
            TryPlace(ref _orangePortal, _portalPrefab);
            try
            {
                _orangePortal.GetComponent<PortalLogic>().AssignColor(_orangeMaterial);
            }
            catch (Exception)
            {
                
            }
        }

        // if both portal are placed, enable portal mechanics
        // (camera movement, clipping plane, eccetera)
        if (_bluePortal != null && _orangePortal != null)
        {
            PortalLogic bl = _bluePortal.GetComponent<PortalLogic>();
            PortalLogic ol = _orangePortal.GetComponent<PortalLogic>();

            bl.SetOtherPortal(_orangePortal, ol.GetSurfaceMaterial());
            ol.SetOtherPortal(_bluePortal, bl.GetSurfaceMaterial());

            //PortalTeleport pt = GetComponent<PortalTeleport>();
            //pt.SetPortals(_bluePortal, _orangePortal);

            bl.EnablePortal(true);
            ol.EnablePortal(true);
        }
    }

    void TryPlace(ref GameObject portalRef, GameObject prefab)
    {
        Vector3 point = new Vector3(_camera.pixelWidth * 0.5f, _camera.pixelHeight * 0.5f, 0);
        Ray ray = _camera.ScreenPointToRay(point);

        if (Physics.Raycast(ray, out RaycastHit hit, Mathf.Infinity, hitMask, QueryTriggerInteraction.Ignore))
        {
            // it must be a GameObject with the tag "PortableSurface"
            if (!hit.transform.CompareTag("PortableSurface")) return;

            // portal placement: the portal should face the same z direction
            // as the surface where it is placed on
            Vector3 forward = hit.normal;

            Transform wallT = hit.transform;
            Vector3 up = wallT.up;
            if (Mathf.Abs(Vector3.Dot(up, forward)) > 0.99f)
            {
                up = wallT.right;
            }

            Quaternion rotation = Quaternion.LookRotation(forward, up);

            Vector3 position = hit.point + hit.normal * surfaceOffset;

            // Adjust position if portal would clip through floor/ceiling
            position = AdjustPortalPosition(position, rotation, hit.transform, forward, up);

            if (portalRef != null)
            {
                Destroy(portalRef);
            }

            portalRef = Instantiate(prefab, position, rotation);
            PortalLogic logic = portalRef.GetComponent<PortalLogic>();
            logic.SetPlayer(this.gameObject);

            portalRef.transform.SetParent(hit.transform, true);

            logic.AdjustTriggerSize();
        }
    }

    // Adjusts portal position to prevent clipping through floor/ceiling
    private Vector3 AdjustPortalPosition(Vector3 originalPosition, Quaternion rotation, Transform wallTransform, Vector3 forward, Vector3 up)
    {
        Vector3 adjustedPosition = originalPosition;
        
        // Get the portal's local up and right vectors
        Vector3 portalUp = rotation * Vector3.up;
        Vector3 portalRight = rotation * Vector3.right;
        
        float halfHeight = portalHeight * 0.5f;
        float halfDepth = portalDepth * 0.5f;
        
        // Check if we're placing on a vertical wall (not floor/ceiling)
        bool isVerticalWall = Mathf.Abs(Vector3.Dot(forward, Vector3.up)) < 0.5f;
        
        if (isVerticalWall)
        {
            // Cast rays from the top and bottom of the portal to check for ground/ceiling
            Vector3 topPoint = originalPosition + portalUp * halfHeight;
            Vector3 bottomPoint = originalPosition - portalUp * halfHeight;
            
            // Check bottom - make sure we're not clipping through the floor
            if (Physics.Raycast(bottomPoint, Vector3.down, out RaycastHit bottomHit, halfHeight + 0.5f, hitMask))
            {
                float distanceFromFloor = bottomHit.distance;
                if (distanceFromFloor < halfDepth)
                {
                    // Move portal up to avoid floor clipping
                    float moveUp = halfHeight - distanceFromFloor + halfDepth;
                    adjustedPosition += portalUp * moveUp;
                }
            }
            
            // Check top - make sure we're not clipping through the ceiling
            if (Physics.Raycast(topPoint, Vector3.up, out RaycastHit topHit, halfHeight + 0.5f, hitMask))
            {
                float distanceFromCeiling = topHit.distance;
                if (distanceFromCeiling < halfDepth)
                {
                    // Move portal down to avoid ceiling clipping
                    float moveDown = halfHeight - distanceFromCeiling + halfDepth;
                    adjustedPosition -= portalUp * moveDown;
                }
            }
        }
        
        return adjustedPosition;
    }

    public GameObject GetPortal(string which)
    {
        return which == "blue" ? _bluePortal : 
            (which == "orange") ? _orangePortal : null;
    }

    void OnGUI()
    {
        int size = 32;
        float posX = _camera.pixelWidth / 2f - size / 4f;
        float posY = _camera.pixelHeight / 2f - size / 2f;
        GUI.Label(new Rect(posX, posY, size, size), "+");
    }
}

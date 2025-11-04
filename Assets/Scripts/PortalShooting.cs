using System;
using UnityEngine;

public class PortalShooting : MonoBehaviour
{
    [SerializeField] private GameObject _portalPrefab;

    [Header("Placement")]
    [SerializeField] private LayerMask hitMask = ~0;
    private float surfaceOffset = 0.0001f;

    [SerializeField] private Material _blueMaterial;
    [SerializeField] private Material _orangeMaterial;
    
    private float portalHeight;
    private float portalWidth;
    private float portalDepth;

    private Camera _camera;
    private GameObject _bluePortal;
    private GameObject _orangePortal;

    void Start()
    {
        _camera = GetComponentInChildren<Camera>();
        _bluePortal = _orangePortal = null;
        
        // Ottieni le dimensioni del portale dal prefab
        GetPortalDimensionsFromPrefab();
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

        if (Physics.Raycast(ray, out RaycastHit hit, Mathf.Infinity, hitMask, QueryTriggerInteraction.Collide))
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
            Vector3 adjustedPosition = AdjustPortalPosition(position, rotation, hit.transform, forward, up);

            // Se la posizione aggiustata è Vector3.zero, significa che non c'è abbastanza spazio
            if (adjustedPosition == Vector3.zero)
            {
                return; // Non posizionare il portale
            }

            position = adjustedPosition;

            if (portalRef != null)
            {
                Destroy(portalRef);
            }

            portalRef = Instantiate(prefab, position, rotation);
            PortalLogic logic = portalRef.GetComponent<PortalLogic>();
            PortalTeleport tp = portalRef.GetComponentInChildren<PortalTeleport>();
            logic.SetPlayer(this.gameObject);
            tp.SetPlayer(this.gameObject);

            portalRef.transform.SetParent(hit.transform, true);

            logic.AdjustTriggerSize();
        }
    }

    // Adjusts portal position to prevent clipping through floor/ceiling
    // Formula: H = HC + ((HP/2) - DP)
    // where H = new portal center height, HC = cursor hit height, HP = portal height, DP = distance from floor
    private Vector3 AdjustPortalPosition(Vector3 originalPosition, Quaternion rotation, Transform wallTransform, Vector3 forward, Vector3 up)
    {
        Vector3 candidatePosition = originalPosition;
        
        // Get the portal's local up and right vectors
        Vector3 portalUp = rotation * Vector3.up;
        Vector3 portalRight = rotation * Vector3.right;
        
        float halfHeight = portalHeight * 0.5f;
        float halfWidth = portalWidth * 0.5f;
        float halfDepth = portalDepth * 0.5f;
        float tolerance = 0.01f; // Tolleranza di sicurezza
        
        // Check if we're placing on a vertical wall (not floor/ceiling)
        bool isVerticalWall = Mathf.Abs(Vector3.Dot(forward, Vector3.up)) < 0.5f;
        
        if (!isVerticalWall)
        {
            return candidatePosition; // Non aggiustare se non è un muro verticale
        }
        
        // Raycast verso le 6 direzioni (aggiunto controllo profondità)
        Vector3 rayStart = originalPosition + forward * 0.1f; // Inizia leggermente distante dal muro

        bool needsAdjustment;

        // Raycast verso l'alto
        if (Physics.Raycast(rayStart, Vector3.up, out RaycastHit upHit, halfHeight, hitMask))
        {
            // Non abbastanza spazio sopra
            needsAdjustment = true;
            candidatePosition.y = upHit.point.y - halfHeight - tolerance;
        }
        
        // Raycast verso il basso
        if (Physics.Raycast(rayStart, Vector3.down, out RaycastHit downHit, halfHeight, hitMask))
        {
            // Non abbastanza spazio sotto
            needsAdjustment = true;
            candidatePosition.y = downHit.point.y + halfHeight + tolerance;
        }
        
        // Raycast orizzontale a destra (rispetto al portale)
        if (Physics.Raycast(rayStart, portalRight, out RaycastHit rightHit, halfWidth, hitMask))
        {
            // Non abbastanza spazio a destra
            needsAdjustment = true;
            float adjustAmount = halfWidth - rightHit.distance + tolerance;
            candidatePosition -= portalRight * adjustAmount;
        }
        
        // Raycast orizzontale a sinistra (rispetto al portale)
        if (Physics.Raycast(rayStart, -portalRight, out RaycastHit leftHit, halfWidth, hitMask))
        {
            // Non abbastanza spazio a sinistra
            needsAdjustment = true;
            float adjustAmount = halfWidth - leftHit.distance + tolerance;
            candidatePosition += portalRight * adjustAmount;
        }
        
        // Ricontrolla se c'è abbastanza spazio con la posizione aggiustata
        // IMPORTANTE: Il raycast parte dalla NUOVA posizione candidata
        rayStart = candidatePosition + forward * 0.1f;
        
        bool hasEnoughSpace = true;
        
        // Ricontrolla verso l'alto
        if (Physics.Raycast(rayStart, Vector3.up, out RaycastHit upCheck, halfHeight, hitMask))
        {
            hasEnoughSpace = false;
        }
        
        // Ricontrolla verso il basso
        if (Physics.Raycast(rayStart, Vector3.down, out RaycastHit downCheck, halfHeight, hitMask))
        {
            hasEnoughSpace = false;
        }
        
        // Ricontrolla a destra
        if (Physics.Raycast(rayStart, portalRight, out RaycastHit rightCheck, halfWidth, hitMask))
        {
            hasEnoughSpace = false;
        }
        
        // Ricontrolla a sinistra
        if (Physics.Raycast(rayStart, -portalRight, out RaycastHit leftCheck, halfWidth, hitMask))
        {
            hasEnoughSpace = false;
        }
        
        if (!hasEnoughSpace)
        {
            return Vector3.zero; // Segnale per non posizionare
        }
        
        return candidatePosition;
    }

    // Ottiene le dimensioni del portale dal prefab
    private void GetPortalDimensionsFromPrefab()
    {
        if (_portalPrefab == null)
        {
            return;
        }
        
        // Prova a ottenere le dimensioni dal Renderer
        Renderer renderer = _portalPrefab.GetComponentInChildren<Renderer>();
        if (renderer != null)
        {
            Bounds bounds = renderer.bounds;
            portalHeight = bounds.size.y;
            portalWidth = bounds.size.x;
            portalDepth = bounds.size.z;
        }
        else
        {
            // Prova con il Collider se non c'è un Renderer
            Collider collider = _portalPrefab.GetComponentInChildren<Collider>();
            if (collider != null)
            {
                Bounds bounds = collider.bounds;
                portalHeight = bounds.size.y;
                portalWidth = bounds.size.x;
                portalDepth = bounds.size.z;
            }
            else
            {
                
                portalHeight = 3.0f;
                portalWidth = 2.0f;
                portalDepth = 0.2f;
            }
        }
        
        
    }

    public GameObject GetPortal(string which)
    {
        return which == "blue" ? _bluePortal :
            (which == "orange") ? _orangePortal : null;
    }
    
    // TODO da una nullreference, strano
    public void DestroyPortals()
    {
        if (_bluePortal != null)
        {
            Destroy(_bluePortal);
            _bluePortal = null;
        }
        if (_orangePortal != null)
        {
            Destroy(_orangePortal);
            _orangePortal = null;
        }
    }

    void OnGUI()
    {
        int size = 32;
        float posX = _camera.pixelWidth / 2f - size / 4f;
        float posY = _camera.pixelHeight / 2f - size / 2f;
        GUI.Label(new Rect(posX, posY, size, size), "+");
    }
}

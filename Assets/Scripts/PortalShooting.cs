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
            Vector3 up;
            
            // Controlliamo se la superficie è orizzontale (pavimento o soffitto)
            if (Mathf.Abs(Vector3.Dot(forward, Vector3.up)) > 0.99f)
            {
                // Orizzontale: l'asse Y (visivo) del portale si allinea 
                // con la direzione Z (forward) del giocatore
                up = this.transform.forward;
            }
            else
            {
                // Verticale: l'asse Y del portale si allinea con l'asse Y del mondo
                up = Vector3.up;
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
    // E controlla che tutti e 4 gli angoli siano su una superficie valida
    private Vector3 AdjustPortalPosition(Vector3 originalPosition, Quaternion rotation, Transform wallTransform, Vector3 forward, Vector3 up)
    {
        Vector3 candidatePosition = originalPosition;
        
        // Get the portal's local up and right vectors
        Vector3 portalUp = rotation * Vector3.up;
        Vector3 portalRight = rotation * Vector3.right;
        
        float halfHeight = portalHeight * 0.5f;
        float halfWidth = portalWidth * 0.5f;
        
        // Distanza per i check: un po' davanti al muro e un po' "dentro"
        float checkOverlap = 0.1f; 
        
        // Definisci i 4 angoli
        Vector3 topLeft = candidatePosition + (portalUp * halfHeight) - (portalRight * halfWidth);
        Vector3 topRight = candidatePosition + (portalUp * halfHeight) + (portalRight * halfWidth);
        Vector3 bottomLeft = candidatePosition - (portalUp * halfHeight) - (portalRight * halfWidth);
        Vector3 bottomRight = candidatePosition - (portalUp * halfHeight) + (portalRight * halfWidth);

        Vector3[] corners = { topLeft, topRight, bottomLeft, bottomRight };

        // Controlla tutti e 4 gli angoli
        foreach (Vector3 corner in corners)
        {
            // Inizia il raggio leggermente *davanti* alla superficie
            Vector3 rayStart = corner + (forward * checkOverlap);
            
            // Lancia il raggio *indietro* verso la superficie per vedere cosa colpisce
            if (Physics.Raycast(rayStart, -forward, out RaycastHit hitInfo, checkOverlap * 2, hitMask))
            {
                // Se colpisce, ma NON è lo stesso muro, allora è una posizione non valida
                if (hitInfo.transform != wallTransform)
                {
                    //Debug.Log("Posizionamento fallito: angolo colpisce un altro oggetto.");
                    return Vector3.zero; // Posizione non valida
                }
            }
            else
            {
                // Non ha colpito nulla (es. fuori dal bordo)
                //Debug.Log("Posizionamento fallito: angolo fuori superficie.");
                return Vector3.zero; // Posizione non valida
            }
        }
        
        // (Opzionale) Qui puoi aggiungere la logica per "spingere" il portale
        // lontano da pavimenti/soffitti se è su un muro verticale,
        // ma il check dei 4 angoli è la parte fondamentale.

        // Tutti i controlli passati, posizione valida
        return candidatePosition;
    }

    // Ottiene le dimensioni del portale dal prefab
    private void GetPortalDimensionsFromPrefab()
    {
        if (_portalPrefab == null)
        {
            Debug.LogError("Portal Prefab non assegnato in PortalShooting!");
            portalHeight = 3.0f; // Valori di fallback
            portalWidth = 2.0f;
            portalDepth = 0.2f;
            return;
        }

        // Cerca un BoxCollider nel prefab, è il modo più affidabile
        BoxCollider collider = _portalPrefab.GetComponentInChildren<BoxCollider>();
        if (collider != null)
        {
            // Usa la 'size' locale del BoxCollider, moltiplicata per la scala del prefab
            Vector3 prefabScale = _portalPrefab.transform.localScale;
            portalHeight = collider.size.y * prefabScale.y;
            portalWidth = collider.size.x * prefabScale.x;
            portalDepth = collider.size.z * prefabScale.z;
        }
        else
        {
            Debug.LogWarning("Prefab del portale non ha BoxCollider. Uso dimensioni di fallback.");
            portalHeight = 3.0f;
            portalWidth = 2.0f;
            portalDepth = 0.2f;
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

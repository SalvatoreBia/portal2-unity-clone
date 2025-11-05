using System;
using UnityEngine;


public class PortalShooting : MonoBehaviour
{
    [SerializeField] private GameObject _portalPrefab;

    [Header("Placement")]
    [SerializeField] private LayerMask hitMask = ~0;
    [SerializeField] private float surfaceOffset = 0.0135f;

    [SerializeField] private Material _blueMaterial;
    [SerializeField] private Material _orangeMaterial;


    // VISIBLE RAYCAST
    [Header("Debug")]
    [Tooltip("Mostra il raycast di piazzamento nella Scene View")]
    public bool visualizzaRaycast = true;
    [Tooltip("Durata in secondi per la linea in Scene View")]
    public float durataDebugScene = 1.0f;
    // END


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
            TryPlace(ref _bluePortal, _portalPrefab, Color.blue);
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
            TryPlace(ref _orangePortal, _portalPrefab, new Color(1f, 0.5f, 0f)); // Arancione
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





    (bool Success, float correctYCoordinate) CheckSpaceDown(Vector3 hitpoint, Color raycastColor, Vector3 vectorTowardsWall)
    {
        float tOffset = 0.001f; //tollerableOffset per essere laschi nel calcolo
        float HP = portalHeight / 1.0f;
        float DP = HP + tOffset;
        Vector3 originOfCheck = hitpoint - (vectorTowardsWall * 0.3f);

        Debug.Log($"Altezza portale: {portalHeight} - Larghezza portale: {portalWidth}");

        // se il raycast non ha hittato un pavimento o comunque una superficie sotto
        if (!LanciaRaycastVisivo(originOfCheck, Vector3.down, out RaycastHit hitDown1, DP, hitMask, QueryTriggerInteraction.Ignore, raycastColor))
        {
            Vector3 puntoBordoInferiore = originOfCheck + (Vector3.down * DP);

            // lanciane uno nel muro, se lanciandolo verso il muro hitta qualcosa
            if (LanciaRaycastVisivo(puntoBordoInferiore, vectorTowardsWall, out RaycastHit hitDown2, 4.0f, hitMask, QueryTriggerInteraction.Ignore, raycastColor))
            {
                // e ciò che hitta è una portableSurface allora ok, puoi posizionare
                if (hitDown2.transform.CompareTag("PortableSurface"))
                {
                    return (true, hitpoint.y);
                }
                else // non puoi piazzarlo su non portableSurfaces
                {
                    return (false, 0.0f);
                }
            }
            else // il raycast non hitta nulla, probabilmente è stato piazzato su una sporgenza, tipo il bordo di un tetto e sotto non c'è il muro su cui piazzarlo
            {
                Debug.Log($"Sporge sotto da qualcosa");
                return (false, 0.0f);
            }

        }
        else // il raycast hitta il pavimento, non c'è abbastanza spazio verticale per posizionare il portale
        {
            Debug.Log($"Hittato nel punto: {hitDown1.point.y}");
            Debug.Log($"Portale provato a posizionare in: {originOfCheck.y}");
            Debug.Log($"Portale dovrebbe essere posizionato in: {hitDown1.point.y + DP}");

            return (false, hitDown1.point.y + DP);
        }
    }

    (bool Success, float correctYCoordinate) CheckSpaceUp(Vector3 hitpoint, Color raycastColor, Vector3 vectorTowardsWall)
    {
        float tOffset = 0.001f; //tollerableOffset per essere laschi nel calcolo
        float HP = portalHeight / 1.0f;
        float DP = HP + tOffset;
        Vector3 originOfCheck = hitpoint - (vectorTowardsWall * 0.3f);

        Debug.Log($"Altezza portale: {portalHeight} - Larghezza portale: {portalWidth}");

        // se il raycast non ha hittato un soffitto o comunque una superficie sopra
        if (!LanciaRaycastVisivo(originOfCheck, Vector3.up, out RaycastHit hitUp1, DP, hitMask, QueryTriggerInteraction.Ignore, raycastColor))
        {
            Vector3 puntoBordoInferiore = originOfCheck + (Vector3.up * DP);

            // lanciane uno nel muro, se lanciandolo verso il muro hitta qualcosa
            if (LanciaRaycastVisivo(puntoBordoInferiore, vectorTowardsWall, out RaycastHit hitUp2, 4.0f, hitMask, QueryTriggerInteraction.Ignore, raycastColor))
            {
                // e ciò che hitta è una portableSurface allora ok, puoi posizionare
                if (hitUp2.transform.CompareTag("PortableSurface"))
                {
                    return (true, hitpoint.y);
                }
                else // non puoi piazzarlo su non portableSurfaces
                {
                    return (false, 0.0f);
                }
            }
            else // il raycast non hitta nulla, probabilmente è stato piazzato su una sporgenza, tipo il bordo di un tetto e sopra non c'è il muro su cui piazzarlo
            {
                Debug.Log($"Sporge sopra da qualcosa");
                return (false, 0.0f);
            }

        }
        else // il raycast hitta il soffitto, non c'è abbastanza spazio verticale per posizionare il portale
        {
            Debug.Log($"Hittato nel punto: {hitUp1.point.y}");
            Debug.Log($"Portale provato a posizionare in: {originOfCheck.y}");
            Debug.Log($"Portale dovrebbe essere posizionato in: {hitUp1.point.y - DP}");

            return (false, hitUp1.point.y + DP);
        }
    }

    void TryPlace(ref GameObject portalRef, GameObject prefab, Color raycastColor)
    {
        Vector3 point = new Vector3(_camera.pixelWidth * 0.5f, _camera.pixelHeight * 0.5f, 0);
        Ray ray = _camera.ScreenPointToRay(point);

        if (LanciaRaycastVisivo(ray.origin, ray.direction, out RaycastHit hit, Mathf.Infinity, hitMask, QueryTriggerInteraction.Ignore, raycastColor))        
        {
            // it must be a GameObject with the tag "PortableSurface"
            if (!hit.transform.CompareTag("PortableSurface")) return;

            // portal placement: the portal should face the same z direction
            // as the surface where it is placed on6
            Vector3 hitSurfaceNormal = hit.normal;
            Vector3 up;


            (bool Success, float correctYCoordinate) checkRaycastDown = CheckSpaceDown(hit.point, raycastColor, -hitSurfaceNormal);
            (bool Success, float correctYCoordinate) checkRaycastUp = CheckSpaceUp(hit.point, raycastColor, -hitSurfaceNormal);
            
            bool downOK = checkRaycastDown.Success;
            bool upOK = checkRaycastUp.Success;

            float y = 0.0f;

            if (downOK && upOK)
            {
                y = checkRaycastDown.correctYCoordinate;
            }
            else if (!downOK)
            {
                y = checkRaycastDown.correctYCoordinate;
            }
            else if (!upOK)
            {
                y = checkRaycastDown.correctYCoordinate;
            }
            else
            {
                y = -500.0f;
                Debug.Log("Non puoi posizionare il portale per problemi di posizionamento verticale");
            }



            // Controlliamo se la superficie è orizzontale (pavimento o soffitto)
            if (Mathf.Abs(Vector3.Dot(hitSurfaceNormal, Vector3.up)) > 0.99f)
            {
                // Orizzontale: l'asse Y (visivo) del portale si allinea 
                // con la direzione Z (hitSurfaceNormal) del giocatore
                up = this.transform.forward;
            }
            else
            {
                // Verticale: l'asse Y del portale si allinea con l'asse Y del mondo
                up = Vector3.up;
            }

            Quaternion rotation = Quaternion.LookRotation(hitSurfaceNormal, up);
            Vector3 position = hit.point + hitSurfaceNormal * surfaceOffset;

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



    // VISIBLE RAYCAST
    /// <summary>
    /// Metodo Wrapper: Esegue un Physics.Raycast e (se richiesto) disegna il
    /// raggio di debug corrispondente nella Scene View.
    /// </summary>
    public bool LanciaRaycastVisivo(Vector3 origine, Vector3 direzione, out RaycastHit infoColpo, float distanza, LayerMask maschera, QueryTriggerInteraction queryTriggerInteraction, Color coloreRaycast)
    {
        // 1. Esegui il Raycast fisico
        bool haColpito = Physics.Raycast(origine, direzione, out infoColpo, distanza, maschera, queryTriggerInteraction);

        // 2. Gestisci la visualizzazione (solo se l'interruttore è attivo)
        if (visualizzaRaycast)
        {
            Color coloreDebug = coloreRaycast;
            float distanzaDebug;

            if (haColpito)
            {
                // Se colpisce, usa il colore specificato fino al punto d'impatto
                distanzaDebug = infoColpo.distance;
            }
            else
            {
                // Se non colpisce, usa un colore più scuro (semitrasparente)
                coloreDebug = new Color(coloreRaycast.r * 0.5f, coloreRaycast.g * 0.5f, coloreRaycast.b * 0.5f, 0.5f);
                distanzaDebug = distanza;
            }

            // Se la distanza è infinita, non possiamo disegnarla. 
            // Usiamo un valore molto grande.
            if (float.IsInfinity(distanzaDebug))
            {
                distanzaDebug = 1000f; // Disegna un raggio di 1000 unità
            }

            // 3. Disegna il raggio di debug
            Debug.DrawRay(origine, direzione.normalized * distanzaDebug, coloreDebug, durataDebugScene);
        }

        // 4. Restituisci il risultato del Raycast
        return haColpito;
    }
    //END


}

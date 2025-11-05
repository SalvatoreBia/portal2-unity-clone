using System;
using System.Threading;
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



    (bool Success, float correctYCoordinate) CheckVerticalSpace(
        Vector3 hitpoint, 
        Color raycastColor, 
        Vector3 vectorTowardsWall, 
        Vector3 checkDirection, 
        float yCorrectionMultiplier)
    {
        float tOffset = 0.001f; //tollerableOffset
        float HP = portalHeight / 2.0f;
        float DP = HP + tOffset;
        float distanceFromWall = vectorTowardsWall * 0.3f;
        Vector3 originOfCheck = hitpoint - (distanceFromWall);

        Debug.Log($"Controllo Spazio Verticale: {checkDirection}"); // Log unificato

        // 1. Lancia un raycast nella direzione di controllo (su o giù)
        if (!LanciaRaycastVisivo(originOfCheck, checkDirection, out RaycastHit hit1, DP, hitMask, QueryTriggerInteraction.Ignore, raycastColor))
        {
            // Non ha colpito nulla (soffitto/pavimento), c'è spazio.
            // Ora controlla che ci sia un muro "dietro" il bordo.
            Vector3 puntoBordo = originOfCheck + (checkDirection * DP);

            // 2. Lancia un raycast dal bordo verso il muro
            if (LanciaRaycastVisivo(puntoBordo, vectorTowardsWall, out RaycastHit hit2, distanceFromWall * 2, hitMask, QueryTriggerInteraction.Ignore, raycastColor))
            {
                // C'è un muro. È una superficie adatta ai portali?
                if (hit2.transform.CompareTag("PortableSurface"))
                {
                    return (true, hitpoint.y); // Successo, la Y originale va bene
                }
                else
                {
                    Debug.Log($"Muro non adatto ai portali (dir: {checkDirection})");
                    return (false, 0.0f); // Muro non adatto ai portali
                }
            }
            else
            {
                // Non c'è un muro (es. sporgenza, bordo di un tetto)
                Debug.Log($"Sporge (dir: {checkDirection})");
                return (false, 0.0f);
            }
        
        
        }
        else 
        {
            // Il raycast ha colpito (soffitto/pavimento), non c'è abbastanza spazio.
            // Calcola la coordinata Y corretta per "spostare" il portale
            
            // Se checkDirection è DOWN (yCorrectionMultiplier = 1.0f) -> hit1.point.y + DP (sposta SU)
            // Se checkDirection è UP (yCorrectionMultiplier = -1.0f) -> hit1.point.y - DP (sposta GIÙ)
            float correctY = hit1.point.y + (DP * yCorrectionMultiplier);
            
            Debug.Log($"Hittato {checkDirection} nel punto: {hit1.point.y}");
            Debug.Log($"Portale dovrebbe essere posizionato in: {correctY}");

            return (false, correctY);
        }
    }

    (bool Success, float correctXCoordinate) CheckHorizontalSpace(
        Vector3 hitpoint,
        Color raycastColor,
        Vector3 vectorTowardsWall,
        Vector3 checkDirection,
        float xCorrectionMultiplier)
    {
        float tOffset = 0.001f; // tollerableOffset
        float WP = portalWidth / 2.0f;
        float DP = WP + tOffset;
        float distanceFromWall = vectorTowardsWall * 0.3f;
        Vector3 originOfCheck = hitpoint - distanceFromWall;

        Debug.Log($"Controllo Spazio Orizzontale: {checkDirection}");

        // 1. Lancia un raycast nella direzione di controllo (sinistra o destra)
        if (!LanciaRaycastVisivo(originOfCheck, checkDirection, out RaycastHit hit1, DP, hitMask, QueryTriggerInteraction.Ignore, raycastColor))
        {
            // Non ha colpito nulla (parete laterale), c'è spazio.
            // Ora controlla che ci sia un muro "dietro" il bordo.
            Vector3 puntoBordo = originOfCheck + (checkDirection * DP);

            // 2. Lancia un raycast dal bordo verso il muro
            if (LanciaRaycastVisivo(puntoBordo, vectorTowardsWall, out RaycastHit hit2, distanceFromWall * 2, hitMask, QueryTriggerInteraction.Ignore, raycastColor))
            {
                // C'è un muro. È una superficie adatta ai portali?
                if (hit2.transform.CompareTag("PortableSurface"))
                {
                    return (true, hitpoint.x); // Successo, la X originale va bene
                }
                else
                {
                    Debug.Log($"Muro non adatto ai portali (dir: {checkDirection})");
                    return (false, 0.0f); // Muro non adatto ai portali
                }
            }
            else
            {
                // Non c'è un muro (es. sporgenza, bordo)
                Debug.Log($"Sporge orizzontalmente (dir: {checkDirection})");
                return (false, 0.0f);
            }
        }
        else
        {
            // Il raycast ha colpito (parete laterale), non c'è abbastanza spazio.
            // Calcola la coordinata X corretta per "spostare" il portale
            
            float correctX = hit1.point.x + (DP * xCorrectionMultiplier);
            
            Debug.Log($"Hittato {checkDirection} nel punto: {hit1.point.x}");
            Debug.Log($"Portale dovrebbe essere posizionato in X: {correctX}");

            return (false, correctX);
        }
    }

    void TryPlace(ref GameObject portalRef, GameObject prefab, Color raycastColor)
    {
        Vector3 point = new Vector3(_camera.pixelWidth * 0.5f, _camera.pixelHeight * 0.5f, 0);
        Ray ray = _camera.ScreenPointToRay(point);

        if (LanciaRaycastVisivo(
            ray.origin, ray.direction, out RaycastHit hit, Mathf.Infinity,
            hitMask, QueryTriggerInteraction.Ignore, raycastColor)
            )        
        {
            // Deve essere un GameObject con il tag "PortableSurface"
            if (!hit.transform.CompareTag("PortableSurface")) return;

            // Posizionamento del portale: il portale deve avere la stessa direzione z
            // della superficie su cui è posizionato
            Vector3 hitSurfaceNormal = hit.normal;
            Vector3 up;

            // Controlliamo se la superficie è un muro (verticale) o orizzontale (pavimento/soffitto)
            float dotProduct = Mathf.Abs(Vector3.Dot(hitSurfaceNormal, Vector3.up));
            bool isWall = dotProduct < 0.1f; // Circa 0 = muro verticale

            Debug.Log($"Dot Product: {dotProduct}, Is Wall: {isWall}");

            // Variabili per i controlli spaziali
            bool validSpaceUp = true;
            bool validSpaceDown = true;
            bool validSpaceLeft = true;
            bool validSpaceRight = true;
            float correctY = hit.point.y;
            float correctX = hit.point.x;

            // Applica i controlli solo se è un muro
            if (isWall)
            {
                float su = 1.0f;
                float giu = -1.0f;

                // Controlli verticali
                (bool Success, float correctYCoordinate) checkRaycastDown = CheckVerticalSpace(
                    hit.point, raycastColor, -hitSurfaceNormal, Vector3.down, giu);
                
                (bool Success, float correctYCoordinate) checkRaycastUp = CheckVerticalSpace(
                    hit.point, raycastColor, -hitSurfaceNormal, Vector3.up, -su);

                validSpaceUp = checkRaycastUp.Success;
                validSpaceDown = checkRaycastDown.Success;

                // Controlli orizzontali
                // Calcola i vettori sinistra e destra rispetto al normale del muro
                Vector3 wallRight = Vector3.Cross(Vector3.up, hitSurfaceNormal).normalized;
                Vector3 wallLeft = -wallRight;

                float destra = -1.0f;
                float sinistra = 1.0f;

                (bool Success, float correctXCoordinate) checkRaycastLeft = CheckHorizontalSpace(
                    hit.point, raycastColor, -hitSurfaceNormal, wallLeft, sinistra);
                
                (bool Success, float correctXCoordinate) checkRaycastRight = CheckHorizontalSpace(
                    hit.point, raycastColor, -hitSurfaceNormal, wallRight, destra);

                validSpaceLeft = checkRaycastLeft.Success;
                validSpaceRight = checkRaycastRight.Success;

                // Determina la posizione finale basata sui controlli
                if (validSpaceUp && validSpaceDown)
                {
                    correctY = checkRaycastDown.correctYCoordinate;
                }
                else if (!validSpaceUp)
                {
                    correctY = checkRaycastUp.correctYCoordinate;
                }
                else if (!validSpaceDown)
                {
                    correctY = checkRaycastDown.correctYCoordinate;
                }
                else
                {
                    // Non c'è spazio verticale sufficiente
                    Debug.Log("Spazio verticale insufficiente per piazzare il portale.");
                    return;
                }

                // Controlla lo spazio orizzontale
                if (validSpaceLeft && validSpaceRight)
                {
                    correctX = hit.point.x; // La X originale va bene
                }
                else if (!validSpaceLeft)
                {
                    correctX = checkRaycastLeft.correctXCoordinate;
                }
                else if (!validSpaceRight)
                {
                    correctX = checkRaycastRight.correctXCoordinate;
                }
                else
                {
                    // Non c'è spazio orizzontale sufficiente
                    Debug.Log("Spazio orizzontale insufficiente per piazzare il portale.");
                    return;
                }
            }

            // Determina l'orientamento del portale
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
            
            // Crea un punto corretto con le coordinate verificate
            Vector3 correctedHitPoint = hit.point;
            if (isWall)
            {
                correctedHitPoint.y = correctY;
                correctedHitPoint.x = correctX;
            }
            
            // Applica il surfaceOffset al punto corretto
            Vector3 position = correctedHitPoint + hitSurfaceNormal * surfaceOffset;

            if (portalRef != null)
            {
                Destroy(portalRef);
            }

            // Se siamo arrivati qui, i controlli sono passati. Istanziamo il portale.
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

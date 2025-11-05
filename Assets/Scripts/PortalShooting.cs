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

    // Esportati per altri componenti: spessore della cornice (frame) lungo ogni asse
    [HideInInspector] public float portalFrameThicknessX = 0f;
    [HideInInspector] public float portalFrameThicknessY = 0f;
    [HideInInspector] public float portalFrameThicknessZ = 0f;

    // Accessori di sola lettura per le dimensioni del portale
    public float PortalHeight => portalHeight;
    public float PortalWidth => portalWidth;
    public float PortalDepth => portalDepth;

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
            // LMB = Blue portal
            TryPlace(ref _bluePortal, _portalPrefab, Color.blue, "BluePortalTag", "OrangePortalTag");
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
            // RMB = Orange portal
            TryPlace(ref _orangePortal, _portalPrefab, new Color(1f, 0.5f, 0f), "OrangePortalTag", "BluePortalTag"); // Arancione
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



    (bool Success, float correctCoordinate) CheckSpace(
        Vector3 hitpoint, 
        Color raycastColor, 
        Vector3 vectorTowardsWall, 
        Vector3 checkDirection, 
        float correctionMultiplier,
        bool isVertical,
        string ownPortalTag,
        string otherPortalTag,
        ref bool blockedByOtherPortal)
    {
        float tOffset = 0.001f; // tollerableOffset
        
        // Usa altezza o larghezza in base al tipo di controllo
        float portalDimension = isVertical ? portalHeight : portalWidth;
        float halfDimension = portalDimension / 2.0f;
        float checkDistance = halfDimension + tOffset;
        
        Vector3 originOfCheck = hitpoint - (vectorTowardsWall * 1.0f);
        string logType = isVertical ? "Verticale" : "Orizzontale";
        
        Debug.Log($"Controllo Spazio {logType}: {checkDirection}");

        // 1. Lancia un raycast nella direzione di controllo
        if (!LanciaRaycastVisivo(originOfCheck, checkDirection, out RaycastHit hit1, checkDistance, hitMask, QueryTriggerInteraction.Ignore, raycastColor)
            || IsOwnPortal(hit1.transform, ownPortalTag))
        {
            // Non ha colpito nulla, c'è spazio.
            // Ora controlla che ci sia un muro "dietro" il bordo.
            Vector3 puntoBordo = originOfCheck + (checkDirection * checkDistance);

            // 2. Lancia un raycast dal bordo verso il muro, se c'è
            if (LanciaRaycastVisivo(puntoBordo, vectorTowardsWall, out RaycastHit hit2, 4.0f, hitMask, QueryTriggerInteraction.Ignore, raycastColor))
            {
                // È una superficie adatta ai portali?
                if (IsPortableSurfaceOrOwnPortal(hit2.transform, ownPortalTag))
                {
                    // la coordinata originale va bene
                    float originalCoordinate = isVertical ? hitpoint.y : hitpoint.x;
                    return (true, originalCoordinate);
                }
                else // non va bene
                {
                    // Se è l'altro portale, blocca subito il piazzamento
                    if (IsOtherPortal(hit2.transform, otherPortalTag))
                    {
                        blockedByOtherPortal = true;
                    }
                    Debug.Log($"Muro non adatto ai portali (dir: {checkDirection})");
                    return (false, 0.0f);
                }
            }
            else
            {
                // Non c'è un muro (es. sporgenza, bordo)
                Debug.Log($"Sporge {logType.ToLower()}mente (dir: {checkDirection})");
                return (false, 0.0f);
            }
        }
        else 
        {
            // Il raycast ha colpito, non c'è abbastanza spazio.
            // Se colpisce l'altro portale, vieta il piazzamento
            if (IsOtherPortal(hit1.transform, otherPortalTag))
            {
                blockedByOtherPortal = true;
                return (false, 0.0f);
            }
            // Calcola la coordinata corretta per "spostare" il portale
            float hitCoordinate = isVertical ? hit1.point.y : hit1.point.x;
            float correctCoordinate = hitCoordinate + (checkDistance * correctionMultiplier);
            
            Debug.Log($"Hittato {checkDirection} nel punto: {hitCoordinate}");
            Debug.Log($"Portale dovrebbe essere posizionato in: {correctCoordinate}");

            return (false, correctCoordinate);
        }
    }

    void TryPlace(ref GameObject portalRef, GameObject prefab, Color raycastColor, string ownPortalTag, string otherPortalTag)
    {
        Vector3 point = new Vector3(_camera.pixelWidth * 0.5f, _camera.pixelHeight * 0.5f, 0);
        Ray ray = _camera.ScreenPointToRay(point);

        if (LanciaRaycastVisivo(
            ray.origin, ray.direction, out RaycastHit hit, Mathf.Infinity,
            hitMask, QueryTriggerInteraction.Ignore, raycastColor)
            )        
        {
            // Valida la superficie iniziale
            if (IsOtherPortal(hit.transform, otherPortalTag)) return; // Non si può piazzare sopra l'altro portale
            if (!IsPortableSurfaceOrOwnPortal(hit.transform, ownPortalTag)) return; // Deve essere PortableSurface o il proprio portale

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
                float su = -1.0f;
                float giu = 1.0f;
                bool blockedByOtherPortal = false;

                // Controlli verticali (isVertical = true)
                (bool Success, float correctYCoordinate) checkRaycastDown = CheckSpace(
                    hit.point, raycastColor, -hitSurfaceNormal, Vector3.down, giu, true, ownPortalTag, otherPortalTag, ref blockedByOtherPortal);
                
                (bool Success, float correctYCoordinate) checkRaycastUp = CheckSpace(
                    hit.point, raycastColor, -hitSurfaceNormal, Vector3.up, su, true, ownPortalTag, otherPortalTag, ref blockedByOtherPortal);

                validSpaceUp = checkRaycastUp.Success;
                validSpaceDown = checkRaycastDown.Success;

                // Controlli orizzontali (isVertical = false)
                // Calcola i vettori sinistra e destra rispetto al normale del muro
                Vector3 wallRight = Vector3.Cross(Vector3.up, hitSurfaceNormal).normalized;
                Vector3 wallLeft = -wallRight;

                float destra = -1.0f;
                float sinistra = 1.0f;

                (bool Success, float correctXCoordinate) checkRaycastLeft = CheckSpace(
                    hit.point, raycastColor, -hitSurfaceNormal, wallLeft, sinistra, false, ownPortalTag, otherPortalTag, ref blockedByOtherPortal);
                
                (bool Success, float correctXCoordinate) checkRaycastRight = CheckSpace(
                    hit.point, raycastColor, -hitSurfaceNormal, wallRight, destra, false, ownPortalTag, otherPortalTag, ref blockedByOtherPortal);

                validSpaceLeft = checkRaycastLeft.Success;
                validSpaceRight = checkRaycastRight.Success;

                // Se uno dei raycast ha incrociato l'altro portale, non è un punto valido
                if (blockedByOtherPortal)
                {
                    Debug.Log("Piazzamento annullato: il raggio di controllo ha incrociato l'altro portale.");
                    return;
                }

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

            if (!isWall)
            {
                // Superfici orizzontali (pavimenti/soffitti): controlli analoghi di spazio sul piano
                // L'asse "up" locale del portale segue la forward del player proiettata sul piano
                Vector3 surfaceNormal = hitSurfaceNormal; // normale del pavimento/soffitto
                Vector3 uAxis = Vector3.ProjectOnPlane(this.transform.forward, surfaceNormal);
                if (uAxis.sqrMagnitude < 1e-4f)
                {
                    // Se la forward è quasi parallela alla normale, usa la right del player proiettata
                    uAxis = Vector3.ProjectOnPlane(this.transform.right, surfaceNormal);
                }
                uAxis = uAxis.normalized;

                // Asse orizzontale del portale sul piano (right locale)
                Vector3 rAxis = Vector3.Cross(surfaceNormal, uAxis).normalized;

                bool blockedByOtherPortalPlane = false;

                // Controlli lungo l'asse "verticale" del portale (uAxis) usando l'altezza del portale
                float halfHeight = portalHeight * 0.5f;
                // Direzione "avanti" sul piano e "indietro" sul piano
                Vector3 dirUPos = uAxis;      float multUPos = -1.0f; // come "su" sui muri (correzione negativa)
                Vector3 dirUNeg = -uAxis;     float multUNeg =  1.0f; // come "giu" sui muri (correzione positiva)

                (bool Success, float SuggestedOffset) checkUPos = CheckSpaceOnPlane(
                    hit.point, raycastColor, surfaceNormal, dirUPos, halfHeight, multUPos, ownPortalTag, otherPortalTag, ref blockedByOtherPortalPlane);
                (bool Success, float SuggestedOffset) checkUNeg = CheckSpaceOnPlane(
                    hit.point, raycastColor, surfaceNormal, dirUNeg, halfHeight, multUNeg, ownPortalTag, otherPortalTag, ref blockedByOtherPortalPlane);

                // Controlli lungo l'asse "orizzontale" del portale (rAxis) usando la larghezza del portale
                float halfWidth = portalWidth * 0.5f;
                Vector3 dirRPos = rAxis;      float multRPos = -1.0f; // destra
                Vector3 dirRNeg = -rAxis;     float multRNeg =  1.0f; // sinistra

                (bool Success, float SuggestedOffset) checkRPos = CheckSpaceOnPlane(
                    hit.point, raycastColor, surfaceNormal, dirRPos, halfWidth, multRPos, ownPortalTag, otherPortalTag, ref blockedByOtherPortalPlane);
                (bool Success, float SuggestedOffset) checkRNeg = CheckSpaceOnPlane(
                    hit.point, raycastColor, surfaceNormal, dirRNeg, halfWidth, multRNeg, ownPortalTag, otherPortalTag, ref blockedByOtherPortalPlane);

                if (blockedByOtherPortalPlane)
                {
                    Debug.Log("Piazzamento annullato: il raggio di controllo ha incrociato l'altro portale (piano orizzontale).");
                    return;
                }

                // Determina gli offset finali sul piano
                float offsetAlongU = 0f;
                if (checkUPos.Success && checkUNeg.Success)
                {
                    offsetAlongU = 0f; // centrato va bene
                }
                else if (!checkUPos.Success && checkUNeg.Success)
                {
                    offsetAlongU = checkUPos.SuggestedOffset;
                }
                else if (checkUPos.Success && !checkUNeg.Success)
                {
                    offsetAlongU = checkUNeg.SuggestedOffset;
                }
                else
                {
                    Debug.Log("Spazio insufficiente lungo l'asse verticale del portale sul piano.");
                    return;
                }

                float offsetAlongR = 0f;
                if (checkRPos.Success && checkRNeg.Success)
                {
                    offsetAlongR = 0f;
                }
                else if (!checkRPos.Success && checkRNeg.Success)
                {
                    offsetAlongR = checkRPos.SuggestedOffset;
                }
                else if (checkRPos.Success && !checkRNeg.Success)
                {
                    offsetAlongR = checkRNeg.SuggestedOffset;
                }
                else
                {
                    Debug.Log("Spazio insufficiente lungo l'asse orizzontale del portale sul piano.");
                    return;
                }

                // l'up del portale si allinea con la direzione forward del giocatore
                up = this.transform.forward;

                // Applica la correzione al punto di impatto
                Vector3 correctedOnPlane = hit.point + (uAxis * offsetAlongU) + (rAxis * offsetAlongR);
                // Sovrascrive le coordinate corrette (usate più sotto)
                correctY = correctedOnPlane.y; // non usate direttamente per il piano ma tenute per coerenza
                correctX = correctedOnPlane.x;

                // Riassegniamo il punto corretto in una variabile temporanea che useremo dopo la rotazione
                hit.point = correctedOnPlane;
            }
            else // se la superficie è un muro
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
            // Assicura che il portale istanziato abbia il tag corretto (utile se il prefab non lo contiene)
            try { portalRef.tag = ownPortalTag; } catch {}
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
        // Conserviamo la scala del prefab (utile per convertire le dimensioni locali del collider)
        Vector3 prefabScale = _portalPrefab.transform.localScale;

        // 1) Proviamo a leggere un BoxCollider (valore locale utile come riferimento)
        BoxCollider collider = _portalPrefab.GetComponentInChildren<BoxCollider>();
        if (collider != null)
        {
            portalHeight = collider.size.y * prefabScale.y;
            portalWidth = collider.size.x * prefabScale.x;
            portalDepth = collider.size.z * prefabScale.z;
        }
        else
        {
            // fallback temporaneo: valori ragionevoli
            portalHeight = 3.0f;
            portalWidth = 2.0f;
            portalDepth = 0.2f;
        }

        // 2) Alcuni prefab hanno una cornice/mesh che si trova fuori dal collider.
        // Per includere la dimensione della cornice (bordo colorato) calcoliamo
        // i bounds complessivi dei Renderer del prefab. Per sicurezza istanziamo
        // temporaneamente il prefab (disattivato) e misuriamo i bounds in world
        // space, quindi aggiorniamo le dimensioni se sono più grandi.
        GameObject temp = null;
        try
        {
            temp = Instantiate(_portalPrefab);
            // Non vogliamo che influisca sulla scena/physics
            temp.SetActive(false);
            temp.transform.position = Vector3.zero;
            temp.transform.rotation = Quaternion.identity;

            Renderer[] rends = temp.GetComponentsInChildren<Renderer>(true);
            if (rends != null && rends.Length > 0)
            {
                // Unisci i bounds di tutti i renderer
                Bounds combined = rends[0].bounds;
                for (int i = 1; i < rends.Length; i++)
                {
                    combined.Encapsulate(rends[i].bounds);
                }

                Vector3 boundsSize = combined.size; // misura in world-space

                // Aggiorna le dimensioni se i renderer sono più grandi del collider
                portalHeight = Mathf.Max(portalHeight, boundsSize.y);
                portalWidth  = Mathf.Max(portalWidth,  boundsSize.x);
                portalDepth  = Mathf.Max(portalDepth,  boundsSize.z);

                // Calcola lo spessore della cornice (frame thickness) rispetto al collider
                if (collider != null)
                {
                    Vector3 colliderWorldSize = new Vector3(
                        collider.size.x * prefabScale.x,
                        collider.size.y * prefabScale.y,
                        collider.size.z * prefabScale.z
                    );

                    portalFrameThicknessX = Mathf.Max(0f, boundsSize.x - colliderWorldSize.x) * 0.5f;
                    portalFrameThicknessY = Mathf.Max(0f, boundsSize.y - colliderWorldSize.y) * 0.5f;
                    portalFrameThicknessZ = Mathf.Max(0f, boundsSize.z - colliderWorldSize.z) * 0.5f;
                }
                else
                {
                    // Se non c'è collider, stimiamo lo spessore come differenza tra renderer e dimensione usata
                    portalFrameThicknessX = Mathf.Max(0f, boundsSize.x - portalWidth) * 0.5f;
                    portalFrameThicknessY = Mathf.Max(0f, boundsSize.y - portalHeight) * 0.5f;
                    portalFrameThicknessZ = Mathf.Max(0f, boundsSize.z - portalDepth) * 0.5f;
                }
            }
        }
        catch (Exception e)
        {
            Debug.LogWarning("Impossibile misurare i renderer del prefab: " + e.Message);
        }
        finally
        {
            if (temp != null)
            {
                Destroy(temp);
            }
        }

        Debug.Log($"Portal dimensions from prefab - H:{portalHeight} W:{portalWidth} D:{portalDepth}");
        Debug.Log($"Portal frame thickness - X:{portalFrameThicknessX} Y:{portalFrameThicknessY} Z:{portalFrameThicknessZ}");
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


    // Helpers per i tag dei portali
    // Ritorna true se questo transform o uno dei genitori ha il tag specificato
    private bool HasTagInParents(Transform t, string tag)
    {
        while (t != null)
        {
            if (t.CompareTag(tag)) return true;
            t = t.parent;
        }
        return false;
    }

    private bool IsOwnPortal(Transform t, string ownPortalTag)
    {
        return HasTagInParents(t, ownPortalTag);
    }

    private bool IsOtherPortal(Transform t, string otherPortalTag)
    {
        return HasTagInParents(t, otherPortalTag);
    }

    private bool IsPortableSurfaceOrOwnPortal(Transform t, string ownPortalTag)
    {
        return t.CompareTag("PortableSurface") || IsOwnPortal(t, ownPortalTag);
    }

    // Controllo dello spazio per portali su superfici orizzontali (pavimenti/soffitti)
    // Restituisce se c'è spazio lungo una direzione del piano e un offset suggerito lungo quell'asse
    // per riposizionare il centro del portale in caso di ostacolo.
    private (bool Success, float SuggestedOffset) CheckSpaceOnPlane(
        Vector3 hitpoint,
        Color raycastColor,
        Vector3 surfaceNormal,
        Vector3 axisDirection,
        float halfDimension,
        float correctionMultiplier,
        string ownPortalTag,
        string otherPortalTag,
        ref bool blockedByOtherPortal)
    {
        float tOffset = 0.001f; // tolleranza
        float checkDistance = halfDimension + tOffset;

        // Punto di origine dei controlli leggermente sopra la superficie
        Vector3 vectorAwayFromSurface = -surfaceNormal; // verso l'aria
        Vector3 originOfCheck = hitpoint - (vectorAwayFromSurface * 1.0f);

        // 1. Raycast lungo l'asse del piano
        if (!LanciaRaycastVisivo(originOfCheck, axisDirection, out RaycastHit hit1, checkDistance, hitMask, QueryTriggerInteraction.Ignore, raycastColor)
            || IsOwnPortal(hit1.transform, ownPortalTag))
        {
            // Nessun ostacolo fino al bordo. Controlla che al bordo ci sia ancora superficie sottostante.
            Vector3 edgePoint = originOfCheck + (axisDirection * checkDistance);
            if (LanciaRaycastVisivo(edgePoint, vectorAwayFromSurface, out RaycastHit hit2, 4.0f, hitMask, QueryTriggerInteraction.Ignore, raycastColor))
            {
                if (IsPortableSurfaceOrOwnPortal(hit2.transform, ownPortalTag))
                {
                    return (true, 0.0f);
                }
                else
                {
                    if (IsOtherPortal(hit2.transform, otherPortalTag))
                    {
                        blockedByOtherPortal = true;
                    }
                    return (false, 0.0f);
                }
            }
            else
            {
                // Siamo oltre il bordo/sporgenza
                return (false, 0.0f);
            }
        }
        else
        {
            // C'è un ostacolo lungo l'asse del piano
            if (IsOtherPortal(hit1.transform, otherPortalTag))
            {
                blockedByOtherPortal = true;
                return (false, 0.0f);
            }

            // Suggerisci un offset del centro opposto all'ostacolo di metà dimensione + tolleranza
            float d = hit1.distance; // distanza dall'origine lungo l'asse
            float suggestedOffset = d + (checkDistance * correctionMultiplier);
            return (false, suggestedOffset);
        }
    }
}

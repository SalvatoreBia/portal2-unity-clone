using System;
using UnityEngine;


public class PortalShooting : MonoBehaviour
{


    private readonly struct PlacementResult
    {
        public readonly bool Success;
        public readonly float CorrectionOffset;

        public PlacementResult(bool success, float correctionOffset = 0f)
        {
            Success = success;
            CorrectionOffset = correctionOffset;
        }

        public void Deconstruct(out bool success, out float correctionOffset)
        {
            success = Success;
            correctionOffset = CorrectionOffset;
        }
    }


    [SerializeField] private GameObject _portalPrefab;

    [Header("Placement")]
    [SerializeField] private LayerMask hitMask = ~0;
    [SerializeField, Range(5, 20)] private int raysPerSide = 10;

    [SerializeField] 
    private Material _blueMaterial;
    [SerializeField] 
    private Material _orangeMaterial;

    [SerializeField, Range(1f, 90f)]
    private float rotationSnapAngle = 15f;

    [Header("Debug")]
    [Tooltip("Mostra il raycast di piazzamento nella Scene View")]
    public bool visualizzaRaycast = true;
    [Tooltip("Durata in secondi per la linea in Scene View")]
    private const float durataDebugScene = 0.5f;

    [Header("Portal Gun Connection")]
    // [SerializeField] private SoundSource _portalGunSoundSource; // Moved to PlayerSoundManager
    [SerializeField] private PortalGunAnimation _portalGunAnimation;
    [SerializeField] private PortalGunSway _portalGunSway;


    [Header("Portal Dimensions")]
    private float portalHeight;
    private float portalWidth;
    private float portalDepth;
    private float surfaceOffset; // Calcolato automaticamente dal pivot del prefab

    [HideInInspector] public float portalFrameThicknessX = 0f;
    [HideInInspector] public float portalFrameThicknessY = 0f;
    [HideInInspector] public float portalFrameThicknessZ = 0f;

    public float PortalHeight => portalHeight;
    public float PortalWidth => portalWidth;
    public float PortalDepth => portalDepth;

    private TeleportableObject _tpObject;
    private FPSInput _fpsInput;

    private Camera _camera;

    // Crosshair state
    private bool _canPlacePortal = false;

    private const float TOLERANCE = 0.001f;
    private const float SURFACE_OFFSET_BUFFER = 0.02f;
    private const float PLANE_THRESHOLD = 0.5f;
    private const float PARALLEL_DOT_THRESHOLD = 0.99f;
    private const float PERPENDICULAR_DOT_THRESHOLD = 0.1f;
    private const float EDGE_CHECK_DISTANCE = 0.3f;
    private const float MIN_PORTAL_SPACING = 0.3f;
    private const float TIGHT_FIT_THRESHOLD = 0.05f;

    private bool CanShootPortals()
    {
        PlayerTeleportStrategy ps = (PlayerTeleportStrategy)_tpObject.GetStrategy();
        return !ps.IsOnPortalSurface() && !_fpsInput.IsOnEmancipationGrill();
    }
    
    private bool AreVectorsParallel(Vector3 a, Vector3 b)
    {
        float dot = Vector3.Dot(a.normalized, b.normalized);
        return Mathf.Abs(dot) > PARALLEL_DOT_THRESHOLD;
    }

    private bool AreVectorsPerpendicular(Vector3 a, Vector3 b)
    {
        float dot = Vector3.Dot(a.normalized, b.normalized);
        return Mathf.Abs(dot) < PERPENDICULAR_DOT_THRESHOLD;
    }

    public bool LanciaRaycastVisivo(
        Vector3 origine, Vector3 direzione, 
        out RaycastHit infoColpo, float distanza, 
        LayerMask maschera, QueryTriggerInteraction queryTriggerInteraction, 
        Color coloreRaycast, float durataRay = durataDebugScene)
    {
        bool haColpito = Physics.Raycast(origine, direzione, out infoColpo, distanza, maschera, queryTriggerInteraction);

        if (visualizzaRaycast)
        {
            Color coloreDebug = haColpito ? coloreRaycast : new Color(coloreRaycast.r * 0.5f, coloreRaycast.g * 0.5f, coloreRaycast.b * 0.5f, 0.5f);
            float distanzaDebug = haColpito ? infoColpo.distance : (float.IsInfinity(distanza) ? 1000f : distanza);

            Debug.DrawRay(origine, direzione.normalized * distanzaDebug, coloreDebug, durataRay);
        }


        return haColpito;
    }

    // raycast con durata doppia
    public bool LanciaRaycastVisivoConDurataDoppia(
        Vector3 origine, Vector3 direzione, 
        out RaycastHit infoColpo, float distanza, 
        LayerMask maschera, QueryTriggerInteraction queryTriggerInteraction, 
        Color coloreRaycast, float durataRay = durataDebugScene*2f)
    {
        return LanciaRaycastVisivo(origine, direzione, out infoColpo, distanza, maschera, queryTriggerInteraction, coloreRaycast, durataRay);
    }

    private static bool IsPortableSurface(Transform t)
    {
        return t.CompareTag("PortableSurface");
    }

    private static bool isEmancipatedSurface(Transform t)
    {
        return t.CompareTag("EmancipatedSurface");
    }

    /*
    private bool isPlayerClippingSurface()
    {
        CapsuleCollider col = GetComponent<CapsuleCollider>();
        
        if (col == null) col = GetComponentInParent<CapsuleCollider>();
        if (col == null) return false;

        Vector3 worldCenter = transform.TransformPoint(col.center);
        
        float height = col.height;
        float radius = col.radius;

        float offset = (height * 0.5f) - radius;

        Vector3 point1 = worldCenter + transform.up * offset;
        Vector3 point2 = worldCenter - transform.up * offset;

        float checkRadius = radius * 0.9f;

        Collider[] hits = Physics.OverlapCapsule(point1, point2, checkRadius, hitMask, QueryTriggerInteraction.Collide);

        foreach (Collider hitCol in hits)
        {
            if (hitCol.transform.root == transform.root) continue;

            if (IsPortableSurface(hitCol.transform) || isEmancipatedSurface(hitCol.transform))
            {
                return true;
            }
        }

        return false;
    }
    */

    void Start()
    {
        _camera = GetComponentInChildren<Camera>();
        GetPortalDimensionsFromPrefab();
        TryGetComponent(out _tpObject);
        TryGetComponent(out _fpsInput);
    }

    void Update()
    {
        bool isHolding = Managers.Player != null && Managers.Player.IsHoldingObject();

        if (isHolding)
        {
            _canPlacePortal = false;
        }
        else
        {
            CheckPortalPlacementAtCrosshair();

            // Controllo input sparo (Tasto Sinistro o Destro)
            if (Input.GetMouseButtonDown(0) || Input.GetMouseButtonDown(1))
            {
                // Se il player è "dentro" il trigger della superficie, non fare nulla.
                if (!CanShootPortals())
                {
                    return; 
                }

                if (Input.GetMouseButtonDown(0))
                {
                    // fai un controllo se il player sta collidendo con il trigger della portal surface
                    FireProjectile(_blueMaterial, "blue");
                    _portalGunAnimation?.Launch_Blue();
                    _portalGunSway?.Shot();
                    Managers.Player.SoundCommunicator?.PlayPortalShootSound();
                }
                else if (Input.GetMouseButtonDown(1))
                {
                    FireProjectile(_orangeMaterial, "orange");
                    _portalGunAnimation?.Launch_Red();
                    _portalGunSway?.Shot();
                    Managers.Player.SoundCommunicator?.PlayPortalShootSound();
                }
            }
        }

        UpdatePortalLinks();
    }




    private void UpdatePortalLinks()
    {
        if (Managers.Portal == null) return;

        GameObject bluePortal = Managers.Portal.GetPortal("blue");
        GameObject orangePortal = Managers.Portal.GetPortal("orange");
        if (bluePortal == null || orangePortal == null) return;

        PortalLogic blueLogic = bluePortal.GetComponent<PortalLogic>();
        PortalLogic orangeLogic = orangePortal.GetComponent<PortalLogic>();

        blueLogic.SetOtherPortal(orangePortal, orangeLogic.GetSurfaceMaterial());
        orangeLogic.SetOtherPortal(bluePortal, blueLogic.GetSurfaceMaterial());

        blueLogic.EnablePortal(true);
        orangeLogic.EnablePortal(true);
    }

    private void CheckPortalPlacementAtCrosshair()
    {
        Vector3 point = new Vector3(_camera.pixelWidth * 0.5f, _camera.pixelHeight * 0.5f, 0);
        Ray ray = _camera.ScreenPointToRay(point);

        bool wasCanPlacePortal = _canPlacePortal;
        _canPlacePortal = false;

        // Logica di controllo esistente
        if (Physics.Raycast(ray.origin, ray.direction, out RaycastHit hit, Mathf.Infinity, hitMask, QueryTriggerInteraction.Collide))
        {
            _canPlacePortal = IsPortableSurface(hit.transform);
        }

        // Se il player sta clippando una superficie, disabilita il piazzamento
        if (_canPlacePortal && !CanShootPortals())
        {
            _canPlacePortal = false;
        }

        // AGGIORNAMENTO VISIVO
        if (Managers.GameMenu != null)
        {
            Managers.GameMenu.SetCrosshairState(_canPlacePortal);
        }
    }

    public bool ProcessPortalHit(RaycastHit hit, Material portalMaterial, string portalColor)
    {
        // Il metodo viene chiamato in PortalProjectile quando il proiettile fisico colpisce qualcosa gli viene passato: 
        // - l'hitinfo
        // - il materiale del portale (perchè avete modificato la firma per aggiungere anche il materiale? boh)
        // - il colore del portale: "blue" | "orange"
        if (!IsPortableSurface(hit.transform))
        {
            return false;
        }

        Vector3 portalUp, portalRight;
        Vector3 hitSurfaceNormal = hit.normal;
        Vector3 correctedHitPoint = hit.point;

        bool isWall = AreVectorsPerpendicular(hitSurfaceNormal, Vector3.up);

        if (isWall)
        {
            portalUp = Vector3.up;
            portalRight = Vector3.Cross(Vector3.up, hitSurfaceNormal).normalized;
        }
        else
        {
            // per soffitti e pavimenti bisogna trovare l'up del portale proiettando l'up del giocatore sulla superficie
            // se il giocatore guarda esattamente perpendicolare alla superficie 
            // proiettiamo il forward del giocatore sul pavimento/soffitto
            // se la proiezione è nulla (camera che guarda esattamente perpendicolare alla superficie) 
            // usiamo up che punta sempre sul forward del player
            Vector3 playerProjectedUp = Vector3.ProjectOnPlane(this.transform.forward, hitSurfaceNormal).normalized;
            if (playerProjectedUp.sqrMagnitude < 0.001f){
                playerProjectedUp = Vector3.ProjectOnPlane(this.transform.up, hitSurfaceNormal).normalized;
            }

            Vector3 referenceUp = Vector3.ProjectOnPlane(Vector3.forward, hitSurfaceNormal).normalized;
            if (referenceUp.sqrMagnitude < 0.001f){
                referenceUp = Vector3.ProjectOnPlane(Vector3.right, hitSurfaceNormal).normalized;
            }

            float angle = Vector3.SignedAngle(referenceUp, playerProjectedUp, hitSurfaceNormal);

            float snappedAngle = Mathf.Round(angle / rotationSnapAngle) * rotationSnapAngle;

            portalUp = Quaternion.AngleAxis(snappedAngle, hitSurfaceNormal) * referenceUp;
            
            portalRight = Vector3.Cross(hitSurfaceNormal, portalUp).normalized;
        }


        // Primo tentativo di piazzamento nel punto mirato
        bool fitSuccess = TryFitPortalOnSurface(hit.point, hitSurfaceNormal, portalUp, portalRight, ref correctedHitPoint, hit.transform);

        if (!fitSuccess && !isWall)
        {
            // Tentativo con rotazione di 90 gradi
            // Ruotiamo i vettori di riferimento: Up diventa Right, Right diventa -Up
            Vector3 rotatedUp = portalRight;
            Vector3 rotatedRight = -portalUp;
            Vector3 rotatedHitPoint = hit.point;

            if (TryFitPortalOnSurface(hit.point, hitSurfaceNormal, rotatedUp, rotatedRight, ref rotatedHitPoint, hit.transform))
            {
                fitSuccess = true;
                portalUp = rotatedUp;
                portalRight = rotatedRight;
                correctedHitPoint = rotatedHitPoint;
            }
        }

        if (!fitSuccess)
        {
            return false;
        }

        Vector3 finalPos = correctedHitPoint + hitSurfaceNormal * surfaceOffset;
        Quaternion rotation = Quaternion.LookRotation(hitSurfaceNormal, portalUp);

        GameObject otherPortal = (portalColor == "blue") ? Managers.Portal.GetPortal("orange") : Managers.Portal.GetPortal("blue");

        if (CheckPortalOverlap(finalPos, rotation, otherPortal))
        {
            // Se non riesce a risolvere la sovrapposizione, fallisce.
            // Se riesce, finalPos viene aggiornato internamente a ResolveOverlap.
            if (!ResolveOverlap(hitSurfaceNormal, portalUp, portalRight, rotation, otherPortal, ref finalPos, hit.transform))
            {
                return false;
            }
        }

        // Qui finalPos è valido (o originale o corretto dallo snapping)
        InstantiatePortal(finalPos, rotation, portalColor, portalMaterial, hit.transform);
        return true;
    }

    private void FireProjectile(Material portalMaterial, string portalColor)
    {
        // 1. Create Projectile
        GameObject proj = GameObject.CreatePrimitive(PrimitiveType.Cube);
        proj.name = "PortalProjectile_" + portalColor;
        proj.transform.localScale = new Vector3(0.2f, 0.2f, 0.2f); // Piccolo cubo
        
        // 2. Spawn from camera
        proj.transform.position = _camera.transform.position + _camera.transform.forward * 0.5f;
        proj.transform.rotation = _camera.transform.rotation;

        Collider col = proj.GetComponent<Collider>();
        if (col) Destroy(col);

        Renderer rend = proj.GetComponent<Renderer>();
        if (rend) rend.material = portalMaterial;

        PortalProjectile pp = proj.AddComponent<PortalProjectile>();
        pp.Speed = 100f; 
        pp.PortalMaterial = portalMaterial;
        pp.PortalColor = portalColor;
        pp.PortalShooting = this;
        pp.HitMask = hitMask;
    }


    private PlacementResult CheckSpaceUnified(
    Vector3 origin, Color raycastColor,
    Vector3 surfaceNormal, Vector3 checkDirection,
    float directionSign, bool isVerticalAxis, 
    Transform originalSurface, string sideName = "")
    {
        // 1. Determina le dimensioni in base all'asse che stiamo controllando
        float checkDimension = isVerticalAxis ? portalHeight : portalWidth;
        float halfCheckDimension = checkDimension / 2.0f;
        float checkDistance = halfCheckDimension + TOLERANCE;

        // 2. Determina la dimensione perpendicolare per distribuire i raggi
        // Se stiamo controllando l'asse verticale, distribuiamo lungo la larghezza, e viceversa.
        float perpDimension = isVerticalAxis ? portalWidth : portalHeight;
        float perpHalfDim = perpDimension * 0.5f;

        Vector3 perpAxis = Vector3.Cross(surfaceNormal, checkDirection).normalized;
        Vector3 originOfCheck = origin + (surfaceNormal * SURFACE_OFFSET_BUFFER);
        Vector3 vectorTowardsSurface = -surfaceNormal;

        float minObstacleDistance = float.MaxValue;
        float maxObstacleDistance = 0f;
        float requiredOffset = 0f;
        bool hasObstacle = false;
        bool hasLoggedHit = false;
        bool hasWall = true;

        for (int i = 0; i < raysPerSide; i++)
        {
            float t = (raysPerSide > 1) ? (i / (float)(raysPerSide - 1)) - 0.5f : 0f;
            Vector3 offset = perpAxis * (t * perpHalfDim * 2f);
            Vector3 rayOrigin = originOfCheck + offset;

            if (LanciaRaycastVisivo(rayOrigin, checkDirection, out RaycastHit hit, checkDistance, hitMask, QueryTriggerInteraction.Collide, raycastColor))
            {
                hasObstacle = true;
                // Teniamo traccia dell'ostacolo più vicino
                if (hit.distance < minObstacleDistance)
                {
                    minObstacleDistance = hit.distance;
                }

                if (!hasLoggedHit && !string.IsNullOrEmpty(sideName))
                {
                    hasLoggedHit = true;
                }
            }
            else
            {
                // se non ha hittato nulla nelle varie direzioni allora lancia un nuovo raycast verso il muro di supporto 
                Vector3 edgePoint = rayOrigin + (checkDirection * checkDistance);

                bool hitSupport = LanciaRaycastVisivo(edgePoint, vectorTowardsSurface, out RaycastHit edgeHit, EDGE_CHECK_DISTANCE, hitMask, QueryTriggerInteraction.Collide, raycastColor);

                // CONDIZIONE MODIFICATA:
                // Il muro manca SE (non colpisce nulla) OPPURE (colpisce un transform DIVERSO dall'originale)
                if (!hitSupport || edgeHit.transform != originalSurface)
                {
                    hasWall = false;
                    Vector3 checkDistanceFromBorder = edgePoint + (vectorTowardsSurface * EDGE_CHECK_DISTANCE);
                    LanciaRaycastVisivo(checkDistanceFromBorder, -checkDirection, out RaycastHit borderHit, checkDistance, hitMask, QueryTriggerInteraction.Collide, raycastColor);
                    if (borderHit.distance > maxObstacleDistance)
                    {
                        maxObstacleDistance = borderHit.distance;
                    }
                }
            }
        }

        // se non ha hittato nessun ostacolo
        if (!hasObstacle && hasWall)
        {
            return new PlacementResult(true, 0f);
        }


        // Calcolo dell'offset di correzione necessario.
        // Se directionSign è 1 (stiamo controllando UP/RIGHT), dobbiamo spostarci in direzione opposta (negativa).
        // Se directionSign è -1 (stiamo controllando DOWN/LEFT), dobbiamo spostarci in direzione positiva.
        if (hasObstacle)
        {
            requiredOffset = (checkDistance - minObstacleDistance) * -directionSign;
        }
        if (!hasWall)
        {
            requiredOffset = maxObstacleDistance * -directionSign;
        }

        return new PlacementResult(false, requiredOffset);
    }


    private (bool, Vector3) ApplyPortalSnapping(Vector3 newPosition, Quaternion newRotation, GameObject existingPortal)
    {
        if (existingPortal == null)
            return (false, newPosition);

        Transform existingTransform = existingPortal.transform;
        Vector3 existingPos = existingTransform.position;
        Quaternion existingRot = existingTransform.rotation;

        // Verifica se i portali sono paralleli
        Vector3 existingForward = existingRot * Vector3.forward;
        Vector3 newForward = newRotation * Vector3.forward;

        if (!AreVectorsParallel(existingForward, newForward))
        {
            return (false, newPosition);
        }

        // Verifica se i portali sono sullo stesso piano
        Vector3 toNew = newPosition - existingPos;
        float distanceFromPlane = Mathf.Abs(Vector3.Dot(toNew, existingForward));
        if (distanceFromPlane > PLANE_THRESHOLD)
        {
            return (false, newPosition);
        }

        // Calcola le coordinate locali 2D
        Vector3 existingUp = existingRot * Vector3.up;
        Vector3 existingRight = existingRot * Vector3.right;

        Vector3 delta = newPosition - existingPos;
        float deltaX = Vector3.Dot(delta, existingRight);
        float deltaY = Vector3.Dot(delta, existingUp);
        float deltaZ = Vector3.Dot(delta, existingForward);

        // Calcola le penetrazioni includendo lo spazio minimo richiesto
        float requiredDistanceX = portalWidth + MIN_PORTAL_SPACING;
        float requiredDistanceY = portalHeight + MIN_PORTAL_SPACING;

        float penetrationX = requiredDistanceX - Mathf.Abs(deltaX);
        float penetrationY = requiredDistanceY - Mathf.Abs(deltaY);

        // Nessun conflitto se non c'è sovrapposizione su entrambi gli assi
        if (penetrationX <= 0f || penetrationY <= 0f)
        {
            return (false, newPosition);
        }

        Vector3 snappedPosition;

        // Snap lungo l'asse di minima penetrazione
        if (penetrationX < penetrationY)
        {
            // Snap orizzontale
            float signX = (Mathf.Abs(deltaX) < 0.001f) ? 1f : Mathf.Sign(deltaX);

            // Applica la distanza minima richiesta tra i portali
            float correctedDeltaX = signX * requiredDistanceX;

            snappedPosition = existingPos +
                             (existingRight * correctedDeltaX) +
                             (existingUp * deltaY) +
                             (existingForward * deltaZ);
        }
        else
        {
            // Snap verticale
            float signY = (Mathf.Abs(deltaY) < 0.001f) ? 1f : Mathf.Sign(deltaY);

            // Applica la distanza minima richiesta tra i portali
            float correctedDeltaY = signY * requiredDistanceY;

            snappedPosition = existingPos +
                             (existingRight * deltaX) +
                             (existingUp * correctedDeltaY) +
                             (existingForward * deltaZ);
        }

        return (true, snappedPosition);
    }

    private bool ResolveOverlap(Vector3 surfaceNormal, Vector3 portalUp, Vector3 portalRight, Quaternion newRot, GameObject existingPortal, ref Vector3 proposedPos, Transform originalSurface)
    {
        if (existingPortal == null) return false;

        Transform existingTr = existingPortal.transform;
        Vector3 existingForward = existingTr.forward;

        // Se non sono sullo stesso piano (o quasi), non proviamo nemmeno a snappare.
        if (!AreVectorsParallel(existingForward, newRot * Vector3.forward)) return false;
        if (Mathf.Abs(Vector3.Dot(proposedPos - existingTr.position, existingForward)) > PLANE_THRESHOLD) return false;

        Vector3 existingUp = existingTr.up;
        Vector3 existingRight = existingTr.right;
        Vector3 delta = proposedPos - existingTr.position;

        float deltaX = Vector3.Dot(delta, existingRight);
        float deltaY = Vector3.Dot(delta, existingUp);
        float deltaZ = Vector3.Dot(delta, existingForward); // Dovrebbe essere vicino a 0

        float requiredDistX = portalWidth + MIN_PORTAL_SPACING;
        float requiredDistY = portalHeight + MIN_PORTAL_SPACING;

        float penetrationX = requiredDistX - Mathf.Abs(deltaX);
        float penetrationY = requiredDistY - Mathf.Abs(deltaY);

        // Calcoliamo le due potenziali posizioni di snap (Orizzontale e Verticale)
        float signX = (Mathf.Abs(deltaX) < 0.001f) ? 1f : Mathf.Sign(deltaX);
        Vector3 snapPosH = existingTr.position + (existingRight * (signX * requiredDistX)) + (existingUp * deltaY) + (existingForward * deltaZ);

        float signY = (Mathf.Abs(deltaY) < 0.001f) ? 1f : Mathf.Sign(deltaY);
        Vector3 snapPosV = existingTr.position + (existingRight * deltaX) + (existingUp * (signY * requiredDistY)) + (existingForward * deltaZ);

        // Decidiamo quale provare per primo in base alla penetrazione minore
        bool tryHorizontalFirst = penetrationX < penetrationY;

        Vector3 bestPos = Vector3.zero;

        // Funzione locale per testare una posizione
        bool TryPosition(Vector3 testRawPos, out Vector3 fittedPos)
        {
            // IMPORTANTE: riportiamo il punto sulla superficie prima del fit, rimuovendo l'offset
            Vector3 testHitPoint = testRawPos - (surfaceNormal * surfaceOffset);
            
            // Verifica preliminare: il punto è dentro un muro? (Evita che TryFit parta dall'interno di un collider)
            // Usiamo una piccola sfera appena sopra la superficie presunta
            if (Physics.CheckSphere(testHitPoint + (surfaceNormal * 0.05f), 0.01f, hitMask, QueryTriggerInteraction.Collide))
            {
                 fittedPos = testRawPos;
                 return false;
            }

            if (TryFitPortalOnSurface(testHitPoint, surfaceNormal, portalUp, portalRight, ref testHitPoint, originalSurface))
            {
                fittedPos = testHitPoint + (surfaceNormal * surfaceOffset);
                // Dopo il fit, dobbiamo assicurarci di non essere rientrati nel portale originale!
                if (!CheckPortalOverlap(fittedPos, newRot, existingPortal))
                {
                    return true;
                }
            }
            fittedPos = testRawPos;
            return false;
        }

        // Tentativo 1 (Preferito)
        if (TryPosition(tryHorizontalFirst ? snapPosH : snapPosV, out bestPos))
        {
            proposedPos = bestPos;
            return true;
        }

        // Tentativo 2 (Fallback)
        if (TryPosition(tryHorizontalFirst ? snapPosV : snapPosH, out bestPos))
        {
            proposedPos = bestPos;
            return true;
        }

        return false;
    }

    private bool CheckPortalOverlap(Vector3 newPosition, Quaternion newRotation, GameObject existingPortal)
    {
        if (existingPortal == null)
            return false;

        // Calcola i 9 punti del nuovo portale
        Vector3[] newPortalPoints = GetPortal9Points(newPosition, newRotation);

        // Ottieni informazioni del portale esistente
        Transform existingTransform = existingPortal.transform;
        Vector3 existingPos = existingTransform.position;
        Quaternion existingRot = existingTransform.rotation;
        Vector3 existingForward = existingRot * Vector3.forward;
        Vector3 existingUp = existingRot * Vector3.up;
        Vector3 existingRight = existingRot * Vector3.right;

        float halfHeight = portalHeight / 2.0f;
        float halfWidth = portalWidth / 2.0f;

        // Controlla se almeno uno dei 9 punti del nuovo portale si trova nell'area del portale esistente
        foreach (Vector3 newPoint in newPortalPoints)
        {
            if (IsPointInPortalArea(newPoint, existingPos, existingUp, existingRight, existingForward, halfHeight, halfWidth))
            {
                return true; // C'è sovrapposizione
            }
        }

        // Controlla anche il caso inverso: punti del portale esistente nell'area del nuovo portale
        Vector3[] existingPortalPoints = GetPortal9Points(existingPos, existingRot);
        Vector3 newForward = newRotation * Vector3.forward;
        Vector3 newUp = newRotation * Vector3.up;
        Vector3 newRight = newRotation * Vector3.right;

        foreach (Vector3 existingPoint in existingPortalPoints)
        {
            if (IsPointInPortalArea(existingPoint, newPosition, newUp, newRight, newForward, halfHeight, halfWidth))
            {
                return true; // C'è sovrapposizione
            }
        }

        return false; // Nessuna sovrapposizione
    }

    /// Calcola 9 punti di controllo per un portale:
    /// - 1 punto centrale
    /// - 4 punti agli angoli (diagonali)
    /// - 4 punti ai punti medi dei lati
    private Vector3[] GetPortal9Points(Vector3 center, Quaternion rotation)
    {
        float halfHeight = portalHeight / 2.0f;
        float halfWidth = portalWidth / 2.0f;

        Vector3 up = rotation * Vector3.up;
        Vector3 right = rotation * Vector3.right;

        Vector3[] points = new Vector3[9];

        // 0: Centro
        points[0] = center;

        // 1-4: Punti medi dei lati (alto, basso, sinistra, destra)
        points[1] = center + up * halfHeight;           // Alto
        points[2] = center - up * halfHeight;           // Basso
        points[3] = center - right * halfWidth;         // Sinistra
        points[4] = center + right * halfWidth;         // Destra

        // 5-8: Angoli (diagonali)
        points[5] = center + up * halfHeight + right * halfWidth;   // Alto-destra
        points[6] = center + up * halfHeight - right * halfWidth;   // Alto-sinistra
        points[7] = center - up * halfHeight + right * halfWidth;   // Basso-destra
        points[8] = center - up * halfHeight - right * halfWidth;   // Basso-sinistra

        return points;
    }

    private bool IsPointInPortalArea(Vector3 pointToCheck, Vector3 portalCenter, Vector3 portalUp, Vector3 portalRight,
                                      Vector3 portalForward, float halfHeight, float halfWidth)
    {
        // Vettore dal centro del portale al punto
        Vector3 toPoint = pointToCheck - portalCenter;

        // Distanza del punto dal piano del portale
        float distanceFromPlane = Mathf.Abs(Vector3.Dot(toPoint, portalForward));

        // Tolleranza per la distanza dal piano (evita falsi positivi tra portali su piani diversi)
        const float planeThreshold = 0.5f;
        if (distanceFromPlane > planeThreshold)
            return false;

        // Coordinate locali del punto nel sistema di riferimento del portale
        float localY = Vector3.Dot(toPoint, portalUp);
        float localX = Vector3.Dot(toPoint, portalRight);

        // Verifica se il punto è all'interno del rettangolo del portale
        return (Mathf.Abs(localY) <= halfHeight && Mathf.Abs(localX) <= halfWidth);
    }

    private float DetermineOffset(PlacementResult checkPos, PlacementResult checkNeg, string axisName = "")
    {
        // Caso 1: Spazio libero da entrambi i lati → nessuno snapping necessario
        if (checkPos.Success && checkNeg.Success)
        {
            return 0f;
        }
        
        // Caso 2: Ostacolo solo in direzione positiva → snap in direzione negativa
        if (!checkPos.Success && checkNeg.Success)
        {
            return checkPos.CorrectionOffset;
        }
        
        // Caso 3: Ostacolo solo in direzione negativa → snap in direzione positiva
        if (checkPos.Success && !checkNeg.Success)
        {
            return checkNeg.CorrectionOffset;
        }
        
        // Caso 4: Ostacoli da ENTRAMBI i lati.
        // Se le correzioni sono piccole (tight fit: la superficie è appena sufficiente),
        // restituiamo l'offset di centraggio invece di fallire.
        float totalCorrection = Mathf.Abs(checkPos.CorrectionOffset) + Mathf.Abs(checkNeg.CorrectionOffset);
        if (totalCorrection <= TIGHT_FIT_THRESHOLD)
        {
            // Centro il portale tra i due vincoli
            return (checkPos.CorrectionOffset + checkNeg.CorrectionOffset) * 0.5f;
        }

        // Superficie troppo piccola → piazzamento impossibile
        return float.NaN;
    }

    private bool TryFitPortalOnSurface(
    Vector3 hitPoint, Vector3 surfaceNormal, 
    Vector3 portalUp, Vector3 portalRight, 
    ref Vector3 correctedHitPoint, Transform originalSurface)
    {
        Vector3 currentHitPoint = hitPoint;
        const int MAX_ITERATIONS = 3;
        bool foundStablePosition = false;
        bool su, giu, sinistra, destra;

        PlacementResult checkDown, checkUp, checkLeft, checkRight;

        float offsetY, offsetX;
        bool isY_Squeezed, isX_Squeezed;


        for (int i = 0; i < MAX_ITERATIONS; i++)
        {
            // 1. Esegui i controlli dalla posizione ATTUALE
            checkDown = CheckSpaceUnified(currentHitPoint, Color.red, surfaceNormal, -portalUp, -1.0f, true, originalSurface, "basso");
            checkUp = CheckSpaceUnified(currentHitPoint, Color.green, surfaceNormal, portalUp, 1.0f, true, originalSurface, "alto");
            checkLeft = CheckSpaceUnified(currentHitPoint, Color.blue, surfaceNormal, -portalRight, -1.0f, false, originalSurface, "sinistra");
            checkRight = CheckSpaceUnified(currentHitPoint, Color.yellow, surfaceNormal, portalRight, 1.0f, false, originalSurface, "destra");

            // 2. Determina gli offset necessari
            offsetY = DetermineOffset(checkUp, checkDown, "Asse Verticale (Y)");
            offsetX = DetermineOffset(checkRight, checkLeft, "Asse Orizzontale (X)");

            isY_Squeezed = float.IsNaN(offsetY);
            isX_Squeezed = float.IsNaN(offsetX);
            Vector3 offsetThisIteration = Vector3.zero;
            Vector3 puntoDiPartenza;
            Vector3 puntoDiPartenzaSu, puntoDiPartenzaGiu, puntoDiPartenzaSinistra, puntoDiPartenzaDestra;

            // 3. Analisi dei casi

            // CASO 1: 
            // Posizione stabile trovata (spazio libero o già corretto in iterazioni prec.)
            // Usiamo una tolleranza per accettare offset residui minimi (tight fit)
            if (!isY_Squeezed && !isX_Squeezed && Mathf.Abs(offsetX) <= TOLERANCE && Mathf.Abs(offsetY) <= TOLERANCE)
            {
                foundStablePosition = true;
                break; // Esci dal loop, abbiamo trovato la posizione
            }
            
            // CASO 2: SPIGOLO
            // Entrambi gli assi sono "schiacciati". Usiamo la logica del tuo script 1.
            if (isY_Squeezed && isX_Squeezed)
            {                
                puntoDiPartenzaSu = currentHitPoint + portalUp * (portalHeight / 2f);
                puntoDiPartenzaGiu = currentHitPoint - portalUp * (portalHeight / 2f);
                puntoDiPartenzaSinistra = currentHitPoint - portalRight * (portalWidth / 2f);
                puntoDiPartenzaDestra = currentHitPoint + portalRight * (portalWidth / 2f);
                
                su = LanciaRaycastVisivoConDurataDoppia(puntoDiPartenzaSu, -surfaceNormal, out _, 0.5f, hitMask, QueryTriggerInteraction.Collide, Color.magenta);
                giu = LanciaRaycastVisivoConDurataDoppia(puntoDiPartenzaGiu, -surfaceNormal, out _, 0.5f, hitMask, QueryTriggerInteraction.Collide, Color.magenta);
                sinistra = LanciaRaycastVisivoConDurataDoppia(puntoDiPartenzaSinistra, -surfaceNormal, out _, 0.5f, hitMask, QueryTriggerInteraction.Collide, Color.magenta);
                destra = LanciaRaycastVisivoConDurataDoppia(puntoDiPartenzaDestra, -surfaceNormal, out _, 0.5f, hitMask, QueryTriggerInteraction.Collide, Color.magenta);


                if (!su)
                {
                    puntoDiPartenza = puntoDiPartenzaSu + (-surfaceNormal * EDGE_CHECK_DISTANCE);
                    LanciaRaycastVisivoConDurataDoppia(puntoDiPartenza, -portalUp, out RaycastHit hitGiu, 2.0f, hitMask, QueryTriggerInteraction.Collide, Color.magenta);
                    offsetThisIteration += -portalUp * hitGiu.distance;
                }
                if (!giu)
                {
                    puntoDiPartenza = puntoDiPartenzaGiu + (-surfaceNormal * EDGE_CHECK_DISTANCE);
                    LanciaRaycastVisivoConDurataDoppia(puntoDiPartenza, portalUp, out RaycastHit hitSu, 2.0f, hitMask, QueryTriggerInteraction.Collide, Color.magenta);
                    offsetThisIteration += portalUp * hitSu.distance;
                }
                if (!sinistra)
                {
                    puntoDiPartenza = puntoDiPartenzaSinistra + (-surfaceNormal * EDGE_CHECK_DISTANCE);
                    LanciaRaycastVisivoConDurataDoppia(puntoDiPartenza, portalRight, out RaycastHit hitDestra, 2.0f, hitMask, QueryTriggerInteraction.Collide, Color.magenta);
                    offsetThisIteration += portalRight * hitDestra.distance;
                }
                if (!destra)
                {
                    puntoDiPartenza = puntoDiPartenzaDestra + (-surfaceNormal * EDGE_CHECK_DISTANCE);
                    LanciaRaycastVisivoConDurataDoppia(puntoDiPartenza, -portalRight, out RaycastHit hitSinistra, 2.0f, hitMask, QueryTriggerInteraction.Collide, Color.magenta);
                    offsetThisIteration += -portalRight * hitSinistra.distance;
                }

                // Applichiamo lo snap all'angolo e interrompiamo il ciclo.
                currentHitPoint += offsetThisIteration*1.001f;
                foundStablePosition = true;
                break; 
            }

            // CASO 3: SCORRIMENTO NORMALE (NON angolo)
            // Applichiamo qualsiasi offset VALIDO e continuiamo il loop.
            if (!isY_Squeezed)
            {
                offsetThisIteration += portalUp * offsetY;
            }
            
            if (!isX_Squeezed)
            {
                offsetThisIteration += portalRight * offsetX;
            }
            
            // Applica l'offset di scorrimento e preparati per la prossima iterazione
            currentHitPoint += offsetThisIteration;
            
        } // Fine del loop for
        
        // Controllo finale
        if (foundStablePosition)
        {
            correctedHitPoint = currentHitPoint;
            // Eseguiamo un ultimo controllo di supporto completo sulla posizione finale
            if (!IsPortalFullySupported(correctedHitPoint, surfaceNormal, portalUp, portalRight))
            {
                // posizione stabile ma fallito il controllo isPortalFullySupported
                return false;
            }
            // Tutto ok
            return true;
        }
        else
        {
            // Non siamo riusciti a trovare una posizione stabile entro le iterazioni
            return false;
        }
    }

    private bool IsPortalFullySupported(Vector3 center, Vector3 surfaceNormal, Vector3 portalUp, Vector3 portalRight)
    {
        float halfHeight = portalHeight / 2f;
        float halfWidth = portalWidth / 2f;

        // Calcoliamo i 4 vertici nello spazio
        Vector3 topLeft = center + (portalUp * halfHeight) - (portalRight * halfWidth);
        Vector3 topRight = center + (portalUp * halfHeight) + (portalRight * halfWidth);
        Vector3 bottomLeft = center - (portalUp * halfHeight) - (portalRight * halfWidth);
        Vector3 bottomRight = center - (portalUp * halfHeight) + (portalRight * halfWidth);

        // Definiamo le direzioni di controllo (verso la superficie)
        Vector3 checkDirection = -surfaceNormal;
        float checkDistance = EDGE_CHECK_DISTANCE + SURFACE_OFFSET_BUFFER; // Un po' più profondo per sicurezza
        
        // Offset per partire leggermente staccati dalla superficie ed evitare auto-collisioni strane
        Vector3 rayOriginOffset = surfaceNormal * SURFACE_OFFSET_BUFFER;

        // Colore per il debug visivo di questa fase
        Color supportCheckColor = Color.cyan;

        // 1. Controlla i lati orizzontali (Superiore e Inferiore)
        for (int i = 0; i < raysPerSide; i++)
        {
            float t = (float)i / (raysPerSide - 1); // Va da 0 a 1

            // Lato superiore
            Vector3 topPoint = Vector3.Lerp(topLeft, topRight, t) + rayOriginOffset;
            if (!CheckSupportPoint(topPoint, checkDirection, checkDistance, supportCheckColor)) return false;

            // Lato inferiore
            Vector3 bottomPoint = Vector3.Lerp(bottomLeft, bottomRight, t) + rayOriginOffset;
            if (!CheckSupportPoint(bottomPoint, checkDirection, checkDistance, supportCheckColor)) return false;
        }

        // 2. Controlla i lati verticali (Sinistro e Destro)
        // Nota: possiamo saltare i vertici estremi perché già controllati nel loop orizzontale, 
        // ma per semplicità e robustezza li ricontrolliamo o partiamo da indice 1 a raysPerSide-2.
        // Qui li ricontrollo per massima sicurezza.
        for (int i = 0; i < raysPerSide; i++)
        {
            float t = (float)i / (raysPerSide - 1);

            // Lato sinistro
            Vector3 leftPoint = Vector3.Lerp(bottomLeft, topLeft, t) + rayOriginOffset;
            if (!CheckSupportPoint(leftPoint, checkDirection, checkDistance, supportCheckColor)) return false;

            // Lato destro
            Vector3 rightPoint = Vector3.Lerp(bottomRight, topRight, t) + rayOriginOffset;
            if (!CheckSupportPoint(rightPoint, checkDirection, checkDistance, supportCheckColor)) return false;
        }

        return true;
    }

    private bool CheckSupportPoint(Vector3 origin, Vector3 direction, float distance, Color debugColor)
    {
        if (LanciaRaycastVisivo(origin, direction, out RaycastHit hit, distance, hitMask, QueryTriggerInteraction.Collide, debugColor))
        {
            if (IsPortableSurface(hit.transform))
            {
                return true;
            }
        }
        return false;
    }

    private void InstantiatePortal(Vector3 position, Quaternion rotation, string portalColor, Material portalMaterial, Transform parent)
    {
        GameObject portalRef = Managers.Portal.GetPortal(portalColor);
        
        // Prima di distruggere il vecchio portale, notifica tutti i player e l'altro portale
        if (portalRef != null)
        {
            // FIX: Notifica i player PRIMA di distruggere il portale per evitare race condition
            PortalLogic oldLogic = portalRef.GetComponent<PortalLogic>();
            if (oldLogic != null)
            {
                Debug.Log($"[PORTAL_SHOOTING] Notifying teleportables before destroying {portalColor} portal.");
                oldLogic.NotifyTeleportablesBeforeDestruction();
            }
            
            string otherColor = (portalColor == "blue") ? "orange" : "blue";
            GameObject otherPortal = Managers.Portal.GetPortal(otherColor);
            
            if (otherPortal != null)
            {
                PortalLogic otherLogic = otherPortal.GetComponent<PortalLogic>();
                if (otherLogic != null)
                {
                    Debug.Log($"[PORTAL_SHOOTING] Notifying {otherColor} portal that {portalColor} is being replaced.");
                    otherLogic.ClearOtherPortal();
                }
            }
            
            Destroy(portalRef);
        }

        portalRef = Instantiate(_portalPrefab, position, rotation);
        // portalRef.tag = portalColor; // is this needed????

        PortalLogic logic = portalRef.GetComponent<PortalLogic>();

        logic.AssignColor(portalMaterial);

        portalRef.transform.SetParent(parent, true);
        // logic.AdjustTriggerSize();
        Managers.Portal.SetPortal(portalRef, portalColor);

        if (Managers.GameMenu != null)
        {
            if (portalColor == "blue")
            {
                Managers.GameMenu.PlaceBluePortal();
            }
            else if (portalColor == "orange")
            {
                Managers.GameMenu.PlaceOrangePortal();
            }
        }
    }

    private void GetPortalDimensionsFromPrefab()
    {
        if (_portalPrefab == null)
        {
            SetDefaultPortalDimensions();
            return;
        }

        Vector3 prefabScale = _portalPrefab.transform.localScale;
        BoxCollider collider = _portalPrefab.GetComponentInChildren<BoxCollider>();

        if (collider != null)
        {
            portalHeight = collider.size.y * prefabScale.y;
            portalWidth = collider.size.x * prefabScale.x;
            portalDepth = collider.size.z * prefabScale.z;
        }
        else
        {
            SetDefaultPortalDimensions();
        }

        CalculateFrameThickness(collider, prefabScale);
    }

    private void SetDefaultPortalDimensions()
    {
        portalHeight = 3.0f;
        portalWidth = 2.0f;
        portalDepth = 0.2f;
        CalculateDefaultSurfaceOffset();
    }

    private void CalculateFrameThickness(BoxCollider collider, Vector3 prefabScale)
    {
        GameObject temp = null;
        try
        {
            temp = Instantiate(_portalPrefab);
            temp.SetActive(false);
            temp.transform.position = Vector3.zero;
            temp.transform.rotation = Quaternion.identity;

            Renderer[] rends = temp.GetComponentsInChildren<Renderer>(true);
            if (rends == null || rends.Length == 0)
            {
                CalculateDefaultSurfaceOffset();
                return;
            }

            Bounds combined = rends[0].bounds;
            for (int i = 1; i < rends.Length; i++)
            {
                combined.Encapsulate(rends[i].bounds);
            }

            Vector3 boundsSize = combined.size;
            portalHeight = Mathf.Max(portalHeight, boundsSize.y);
            portalWidth = Mathf.Max(portalWidth, boundsSize.x);
            portalDepth = Mathf.Max(portalDepth, boundsSize.z);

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
                portalFrameThicknessX = Mathf.Max(0f, boundsSize.x - portalWidth) * 0.5f;
                portalFrameThicknessY = Mathf.Max(0f, boundsSize.y - portalHeight) * 0.5f;
                portalFrameThicknessZ = Mathf.Max(0f, boundsSize.z - portalDepth) * 0.5f;
            }

            float pivotOffset = combined.center.z; 
            float backFaceOffset = pivotOffset + (boundsSize.z * 0.5f); 

            const float SURFACE_BUFFER = 0.01f;
            surfaceOffset = backFaceOffset + SURFACE_BUFFER;
        }
        catch (Exception)
        {
            CalculateDefaultSurfaceOffset();
        }
        finally
        {
            if (temp != null)
            {
                Destroy(temp);
            }
        }
    }

    private void CalculateDefaultSurfaceOffset()
    {
        const float SURFACE_BUFFER = 0.01f;
        surfaceOffset = (portalDepth * 0.5f) + SURFACE_BUFFER;
    }

    public void DestroyPortals()
    {
        GameObject bluePortal = Managers.Portal.GetPortal("blue");
        if (bluePortal != null)
        {
            Destroy(bluePortal);
            Managers.Portal.SetPortal(null, "blue");
            if (Managers.GameMenu != null) Managers.GameMenu.UnplaceBluePortal();
        }
        GameObject orangePortal = Managers.Portal.GetPortal("orange");
        if (orangePortal != null)
        {
            Destroy(orangePortal);
            Managers.Portal.SetPortal(null, "orange");
            if (Managers.GameMenu != null) Managers.GameMenu.UnplaceOrangePortal();
        }
    }

}

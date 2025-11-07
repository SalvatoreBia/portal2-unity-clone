using System;
using UnityEngine;


public class PortalShooting : MonoBehaviour
{


    private readonly struct PlacementResult
    {
        public readonly bool Success;
        public readonly float Correction; // Unifica CorrectCoordinate e SuggestedOffset

        public PlacementResult(bool success, float correction = 0f)
        {
            Success = success;
            Correction = correction;
        }

        // Opzionale: Deconstructor per permettere ancora l'uso simile alle tuple: var (success, val) =Result;
        public void Deconstruct(out bool success, out float correction)
        {
            success = Success;
            correction = Correction;
        }
    }


    [SerializeField] private GameObject _portalPrefab;

    [Header("Placement")]
    [SerializeField] private LayerMask hitMask = ~0;
    [SerializeField, Range(5, 20)] private int raysPerSide = 10;

    [SerializeField] private Material _blueMaterial;
    [SerializeField] private Material _orangeMaterial;

    [Header("Debug")]
    [Tooltip("Mostra il raycast di piazzamento nella Scene View")]
    public bool visualizzaRaycast = true;
    [Tooltip("Durata in secondi per la linea in Scene View")]
    public float durataDebugScene = 1.0f;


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


    private Camera _camera;
    private GameObject _bluePortal;
    private GameObject _orangePortal;

    // Crosshair state
    private bool _canPlacePortal = false;

    // Constants
    private const float TOLERANCE = 0.001f;
    private const float SURFACE_OFFSET_BUFFER = 0.02f;
    private const float PLANE_THRESHOLD = 0.5f;
    private const float PARALLEL_DOT_THRESHOLD = 0.99f;
    private const float EDGE_CHECK_DISTANCE = 0.3f;
    private const float MIN_PORTAL_SPACING = 0.3f; // Spazio minimo tra i portali


    void Start()
    {
        _camera = GetComponentInChildren<Camera>();
        GetPortalDimensionsFromPrefab();
    }

    void Update()
    {
        // Continuously check if we can place a portal at crosshair position
        CheckPortalPlacementAtCrosshair();

        if (Input.GetMouseButtonDown(0))
        {
            TryPlace(ref _bluePortal, _blueMaterial, "BluePortalTag");
        }
        else if (Input.GetMouseButtonDown(1))
        {
            TryPlace(ref _orangePortal, _orangeMaterial, "OrangePortalTag");
        }

        UpdatePortalLinks();
    }

    void OnGUI()
    {
        DrawCrosshair();
    }


    private void UpdatePortalLinks()
    {
        if (_bluePortal == null || _orangePortal == null) return;

        PortalLogic blueLogic = _bluePortal.GetComponent<PortalLogic>();
        PortalLogic orangeLogic = _orangePortal.GetComponent<PortalLogic>();

        blueLogic.SetOtherPortal(_orangePortal, orangeLogic.GetSurfaceMaterial());
        orangeLogic.SetOtherPortal(_bluePortal, blueLogic.GetSurfaceMaterial());

        blueLogic.EnablePortal(true);
        orangeLogic.EnablePortal(true);
    }


    private void CheckPortalPlacementAtCrosshair()
    {
        Vector3 point = new Vector3(_camera.pixelWidth * 0.5f, _camera.pixelHeight * 0.5f, 0);
        Ray ray = _camera.ScreenPointToRay(point);

        // Perform a simple raycast check without debug visualization (silent check)
        if (!Physics.Raycast(ray.origin, ray.direction, out RaycastHit hit, Mathf.Infinity, hitMask, QueryTriggerInteraction.Collide))
        {
            _canPlacePortal = false;
            return;
        }

        // Check if the surface is suitable for portal placement
        if (!IsPortableSurface(hit.transform))
        {
            _canPlacePortal = false;
            return;
        }

        // Basic check passed - portal can potentially be placed
        _canPlacePortal = true;
    }

    void TryPlace(ref GameObject portalRef, Material portalMaterial, string portalTag)
    {
        Vector3 point = new Vector3(_camera.pixelWidth * 0.5f, _camera.pixelHeight * 0.5f, 0);
        Ray ray = _camera.ScreenPointToRay(point);

        // se non hitta nulla esci
        if (!LanciaRaycastVisivo(ray.origin, ray.direction, out RaycastHit hit, 700.0f, hitMask, QueryTriggerInteraction.Collide, Color.white))
        {
            return;
        }

        // se hitta una superficie diversa da PortableSurface esci
        if (!IsPortableSurface(hit.transform))
        {
            return;
        }

        Vector3 hitSurfaceNormal = hit.normal;
        float dotProduct = Mathf.Abs(Vector3.Dot(hitSurfaceNormal, Vector3.up)); // prodotto scalare tra normale superficie hittata e up del mondo
        bool isWall = dotProduct < 0.1f; // se è vicino a 0 sono perpendicolari (una parete), se è vicino a 1 sono parallele (soffitto o pavimento)

        Vector3 up;
        float correctY = hit.point.y;
        float correctX = hit.point.x;

        if (isWall)
        {
            if (!PlaceOnWall(hit, hitSurfaceNormal, ref correctY, ref correctX))
            {
                return;
            }
            up = Vector3.up;
        }
        else
        {
            if (!PlaceOnHorizontalSurface(hit, hitSurfaceNormal, ref correctY, ref correctX))
            {
                return;
            }
            up = this.transform.forward;
        }

        Quaternion rotation = Quaternion.LookRotation(hitSurfaceNormal, up);

        Vector3 correctedHitPoint = hit.point;
        correctedHitPoint.y = correctY;
        correctedHitPoint.x = correctX;


        // Usa il surfaceOffset calcolato automaticamente dal pivot del prefab
        Vector3 position = correctedHitPoint + hitSurfaceNormal * surfaceOffset;

        // Applica lo snapping se c'è un conflitto con l'altro portale
        GameObject otherPortal = (portalTag == "BluePortalTag") ? _orangePortal : _bluePortal;
        var (hasConflict, snappedPosition) = ApplyPortalSnapping(position, rotation, otherPortal);

        if (hasConflict)
        {
            Debug.Log($"Snapping applicato! Posizione originale: {position}, Nuova posizione: {snappedPosition}");
            position = snappedPosition;

            // Questo controllo ora dovrebbe funzionare grazie al SNAP_BUFFER
            if (CheckPortalOverlap(position, rotation, otherPortal))
            {
                Debug.LogWarning("Anche dopo lo snapping c'è sovrapposizione. Piazzamento annullato.");
                return;
            }
        }

        InstantiatePortal(ref portalRef, position, rotation, portalTag, portalMaterial, hit.transform);
    }


    private PlacementResult CheckSpaceOnPlane(
        Vector3 hitpoint, Color raycastColor,
        Vector3 surfaceNormal, Vector3 axisDirection,
        float halfDimension, float correctionMultiplier, string sideName = "")
    {
        float checkDistance = halfDimension + TOLERANCE;
        Vector3 vectorTowardsSurface = -surfaceNormal;
        Vector3 originOfCheck = hitpoint + (surfaceNormal * SURFACE_OFFSET_BUFFER);

        // Determina l'asse perpendicolare per distribuire i raggi
        Vector3 perpAxis = Vector3.Cross(surfaceNormal, axisDirection).normalized;
        float perpHalfDim = portalWidth * 0.5f; // Assumiamo larghezza per la distribuzione

        // Esegui multiple raycast distribuite lungo la dimensione perpendicolare
        float closestObstacleDistance = float.MaxValue;
        bool hasObstacle = false;
        int validEdgeChecks = 0;
        bool hasLoggedHit = false;

        for (int i = 0; i < raysPerSide; i++)
        {
            float t = (raysPerSide > 1) ? (i / (float)(raysPerSide - 1)) - 0.5f : 0f; // Da -0.5 a 0.5
            Vector3 offset = perpAxis * (t * perpHalfDim * 2f);
            Vector3 rayOrigin = originOfCheck + offset;

            // Raycast lungo l'asse di controllo
            if (LanciaRaycastVisivo(rayOrigin, axisDirection, out RaycastHit hit, checkDistance, hitMask, QueryTriggerInteraction.Collide, raycastColor))
            {
                hasObstacle = true;
                closestObstacleDistance = Mathf.Min(closestObstacleDistance, hit.distance);

                // Log only once per side
                if (!hasLoggedHit && !string.IsNullOrEmpty(sideName))
                {
                    Debug.Log($"lato {sideName} ha colpito {hit.collider.gameObject.name}");
                    hasLoggedHit = true;
                }
            }
            else
            {
                // Verifica che ci sia ancora superficie sotto al bordo
                Vector3 edgePoint = rayOrigin + (axisDirection * checkDistance);
                if (LanciaRaycastVisivo(edgePoint, vectorTowardsSurface, out RaycastHit edgeHit, EDGE_CHECK_DISTANCE, hitMask, QueryTriggerInteraction.Collide, raycastColor))
                {
                    if (IsPortableSurface(edgeHit.transform))
                    {
                        validEdgeChecks++;
                    }
                }
            }
        }

        // Se non c'è nessun ostacolo ma non ci sono abbastanza superfici valide ai bordi
        if (!hasObstacle && validEdgeChecks < raysPerSide * 0.5f)
        {
            return new PlacementResult(false);
        }

        if (!hasObstacle)
        {
            return new PlacementResult(true);
        }

        // Calcola l'offset suggerito basato sull'ostacolo più vicino
        float suggestedOffset = closestObstacleDistance + (checkDistance * (-correctionMultiplier));
        return new PlacementResult(false, suggestedOffset);
    }

    /// <summary>
    /// Controlla lo spazio disponibile su pareti usando multiple raycast.
    /// </summary>
    private PlacementResult CheckSpace(
        Vector3 hitpoint, Color raycastColor,
        Vector3 surfaceNormal, Vector3 checkDirection,
        float correctionMultiplier, bool isVertical, string sideName = "")
    {
        float portalDimension = isVertical ? portalHeight : portalWidth;
        float halfDimension = portalDimension / 2.0f;
        float checkDistance = halfDimension + TOLERANCE;

        Vector3 vectorTowardsSurface = -surfaceNormal;
        Vector3 originOfCheck = hitpoint + (surfaceNormal * SURFACE_OFFSET_BUFFER);

        // Determina l'asse perpendicolare alla direzione di controllo
        Vector3 perpAxis;
        if (isVertical)
        {
            // Per controlli verticali, distribuisci orizzontalmente
            perpAxis = Vector3.Cross(surfaceNormal, Vector3.up).normalized;
            if (perpAxis.sqrMagnitude < 0.01f)
            {
                perpAxis = Vector3.Cross(surfaceNormal, Vector3.forward).normalized;
            }
        }
        else
        {
            // Per controlli orizzontali, distribuisci verticalmente
            perpAxis = Vector3.up;
        }

        float perpDimension = isVertical ? portalWidth : portalHeight;
        float perpHalfDim = perpDimension * 0.5f;

        // Esegui multiple raycast
        float closestObstacleDistance = float.MaxValue;
        bool hasObstacle = false;
        int validEdgeChecks = 0;
        float closestValidHitCoordinate = 0f;
        bool hasLoggedHit = false;

        for (int i = 0; i < raysPerSide; i++)
        {
            float t = (raysPerSide > 1) ? (i / (float)(raysPerSide - 1)) - 0.5f : 0f;
            Vector3 offset = perpAxis * (t * perpHalfDim * 2f);
            Vector3 rayOrigin = originOfCheck + offset;

            if (LanciaRaycastVisivo(rayOrigin, checkDirection, out RaycastHit hit, checkDistance, hitMask, QueryTriggerInteraction.Collide, raycastColor))
            {
                hasObstacle = true;
                if (hit.distance < closestObstacleDistance)
                {
                    closestObstacleDistance = hit.distance;
                    closestValidHitCoordinate = isVertical ? hit.point.y : hit.point.x;
                }

                // Log only once per side
                if (!hasLoggedHit && !string.IsNullOrEmpty(sideName))
                {
                    Debug.Log($"lato {sideName} ha colpito {hit.collider.gameObject.name}");
                    hasLoggedHit = true;
                }
            }
            else
            {
                // Verifica che ci sia un muro dietro il bordo
                Vector3 edgePoint = rayOrigin + (checkDirection * checkDistance);
                if (LanciaRaycastVisivo(edgePoint, vectorTowardsSurface, out RaycastHit edgeHit, EDGE_CHECK_DISTANCE, hitMask, QueryTriggerInteraction.Collide, raycastColor))
                {
                    if (IsPortableSurface(edgeHit.transform))
                    {
                        validEdgeChecks++;
                    }
                }
            }
        }

        // Se non c'è ostacolo e ci sono abbastanza superfici valide
        if (!hasObstacle)
        {
            if (validEdgeChecks >= raysPerSide * 0.7f) // Almeno 70% dei raggi devono trovare superficie valida
            {
                float originalCoordinate = isVertical ? hitpoint.y : hitpoint.x;
                return new PlacementResult(true, originalCoordinate);
            }
            return new PlacementResult(false);
        }

        // C'è un ostacolo, calcola la coordinata corretta
        float correctCoordinate = closestValidHitCoordinate + (checkDistance * (-correctionMultiplier));
        return new PlacementResult(false, correctCoordinate);
    }


    /// <summary>
    /// Applica lo snapping basato sul Minimum Penetration Vector (MPV).
    /// Ritorna (hasConflict, snappedPosition)
    /// </summary>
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

        float parallelDot = Vector3.Dot(existingForward, newForward);
        if (Mathf.Abs(parallelDot) < PARALLEL_DOT_THRESHOLD)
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

        Debug.Log($"Conflitto rilevato! PenetrationX={penetrationX:F3}, PenetrationY={penetrationY:F3}, DeltaX={deltaX:F3}, DeltaY={deltaY:F3}");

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

            Debug.Log($"Snap orizzontale: signX={signX}, correctedDeltaX={correctedDeltaX:F3}");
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

            Debug.Log($"Snap verticale: signY={signY}, correctedDeltaY={correctedDeltaY:F3}");
        }

        return (true, snappedPosition);
    }

    /// Usa 9 punti di controllo: centro, 4 angoli (diagonali) e 4 punti medi dei lati.
    /// NOTA: Questa funzione è mantenuta per compatibilità ma ora usiamo ApplyPortalSnapping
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


    // controlla che le condizioni di spazio di entrambi i lati di uno stesso asse siano soddisfatte
    private bool checkBothConditions(PlacementResult a, PlacementResult b, ref float correctY)
    {
        if (!a.Success && !b.Success)
        {
            return false; // Not enough vertical space
        }


        if (a.Success && b.Success)
        {
            correctY = b.Correction;
        }
        else if (!a.Success)
        {
            correctY = a.Correction;
        }
        else if (!b.Success)
        {
            correctY = b.Correction;
        }

        return true;
    }


    private bool PlaceOnWall(RaycastHit hit, Vector3 hitSurfaceNormal, ref float correctY, ref float correctX)
    {
        // prodotto vettoriale tra up del mondo e normale superficie hittata per ottenere direzioni orizzontali sulla parete, la positiva è destra, la negativa sinistra
        Vector3 wallRight = Vector3.Cross(Vector3.up, hitSurfaceNormal).normalized;
        Vector3 wallLeft = -wallRight;

        var checkDown = CheckSpace(hit.point, Color.red, hitSurfaceNormal, Vector3.down, -1.0f, true, "basso");
        var checkUp = CheckSpace(hit.point, Color.green, hitSurfaceNormal, Vector3.up, 1.0f, true, "alto");
        var checkLeft = CheckSpace(hit.point, Color.blue, hitSurfaceNormal, wallLeft, -1.0f, false, "sinistra");
        var checkRight = CheckSpace(hit.point, Color.yellow, hitSurfaceNormal, wallRight, 1.0f, false, "destra");

        checkBothConditions(checkUp, checkDown, ref correctY);
        checkBothConditions(checkLeft, checkRight, ref correctX);

        return true;
    }

    private bool PlaceOnHorizontalSurface(RaycastHit hit, Vector3 hitSurfaceNormal, ref float correctY, ref float correctX)
    {
        Vector3 surfaceNormal = hitSurfaceNormal;
        Vector3 uAxis = Vector3.ProjectOnPlane(this.transform.forward, surfaceNormal);
        if (uAxis.sqrMagnitude < 1e-4f)
        {
            uAxis = Vector3.ProjectOnPlane(this.transform.right, surfaceNormal);
        }
        uAxis = uAxis.normalized;

        Vector3 rAxis = Vector3.Cross(surfaceNormal, uAxis).normalized;

        float halfHeight = portalHeight * 0.5f;
        float halfWidth = portalWidth * 0.5f;

        var checkUPos = CheckSpaceOnPlane(hit.point, Color.green, surfaceNormal, uAxis, halfHeight, -1.0f, "avanti (U+)");
        var checkUNeg = CheckSpaceOnPlane(hit.point, Color.red, surfaceNormal, -uAxis, halfHeight, 1.0f, "indietro (U-)");
        var checkRPos = CheckSpaceOnPlane(hit.point, Color.yellow, surfaceNormal, rAxis, halfWidth, -1.0f, "destra (R+)");
        var checkRNeg = CheckSpaceOnPlane(hit.point, Color.blue, surfaceNormal, -rAxis, halfWidth, 1.0f, "sinistra (R-)");

        // Determine offset along U axis
        float offsetAlongU = DetermineOffset(checkUPos, checkUNeg);
        if (float.IsNaN(offsetAlongU)) return false;

        // Determine offset along R axis
        float offsetAlongR = DetermineOffset(checkRPos, checkRNeg);
        if (float.IsNaN(offsetAlongR)) return false;

        Vector3 correctedOnPlane = hit.point + (uAxis * offsetAlongU) + (rAxis * offsetAlongR);
        correctY = correctedOnPlane.y;
        correctX = correctedOnPlane.x;
        hit.point = correctedOnPlane;

        return true;
    }

    private float DetermineOffset(PlacementResult checkPos, PlacementResult checkNeg)
    {
        if (checkPos.Success && checkNeg.Success)
        {
            return 0f;
        }
        else if (!checkPos.Success && checkNeg.Success)
        {
            return checkPos.Correction;
        }
        else if (checkPos.Success && !checkNeg.Success)
        {
            return checkNeg.Correction;
        }
        else
        {
            return float.NaN; // Not enough space
        }
    }

    private void InstantiatePortal(ref GameObject portalRef, Vector3 position, Quaternion rotation, string portalTag, Material portalMaterial, Transform parent)
    {
        if (portalRef != null)
        {
            Destroy(portalRef);
        }

        portalRef = Instantiate(_portalPrefab, position, rotation);
        portalRef.tag = portalTag;

        PortalLogic logic = portalRef.GetComponent<PortalLogic>();
        PortalTeleport tp = portalRef.GetComponentInChildren<PortalTeleport>();

        logic.AssignColor(portalMaterial);
        logic.SetPlayer(this.gameObject);
        tp.SetPlayer(this.gameObject);

        portalRef.transform.SetParent(parent, true);
        logic.AdjustTriggerSize();
    }

    private void GetPortalDimensionsFromPrefab()
    {
        if (_portalPrefab == null)
        {
            Debug.LogError("Portal Prefab not assigned in PortalShooting!");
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

        Debug.Log($"Portal dimensions - H:{portalHeight:F3} W:{portalWidth:F3} D:{portalDepth:F3}");
        Debug.Log($"Portal frame thickness - X:{portalFrameThicknessX:F3} Y:{portalFrameThicknessY:F3} Z:{portalFrameThicknessZ:F3}");
        Debug.Log($"Surface offset calculated: {surfaceOffset:F3}");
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

            // NUOVO: Calcola il surfaceOffset basato sulla posizione del pivot
            // Il pivot è a (0,0,0) in coordinate locali
            // combined.center contiene la posizione del centro geometrico del modello
            // Se il pivot è sul retro (Z negativo), combined.center.z sarà positivo
            // Se il pivot è al centro, combined.center.z sarà ~0
            float pivotOffset = combined.center.z; // Distanza dal pivot al centro geometrico lungo Z
            float backFaceOffset = pivotOffset + (boundsSize.z * 0.5f); // Distanza dal pivot alla faccia posteriore

            // surfaceOffset = distanza minima per evitare che il portale penetri nel muro
            // Aggiungiamo un piccolo buffer per sicurezza
            const float SURFACE_BUFFER = 0.01f;
            surfaceOffset = backFaceOffset + SURFACE_BUFFER;

            Debug.Log($"Pivot analysis - Center offset: {pivotOffset:F3}, Back face: {backFaceOffset:F3}, Surface offset: {surfaceOffset:F3}");
        }
        catch (Exception e)
        {
            Debug.LogWarning("Unable to measure prefab renderers: " + e.Message);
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
        // Fallback: assume il pivot al centro
        const float SURFACE_BUFFER = 0.01f;
        surfaceOffset = (portalDepth * 0.5f) + SURFACE_BUFFER;
    }

    public GameObject GetPortal(string which)
    {
        return which == "blue" ? _bluePortal : (which == "orange") ? _orangePortal : null;
    }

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

    private void DrawCrosshair()
    {
        int size = 32;
        float posX = _camera.pixelWidth / 2f - size / 4f;
        float posY = _camera.pixelHeight / 2f - size / 2f;

        // Set color based on whether we can place a portal
        Color crosshairColor = _canPlacePortal ? Color.white : Color.red;
        GUI.color = crosshairColor;
        GUI.Label(new Rect(posX, posY, size, size), "+");
        GUI.color = Color.white; // Reset to default
    }

    // lancia un raycast, lo mostra nello scene editor e ritorna true se ha colito qualcosa (viceversa false)
    public bool LanciaRaycastVisivo(Vector3 origine, Vector3 direzione, out RaycastHit infoColpo, float distanza, LayerMask maschera, QueryTriggerInteraction queryTriggerInteraction, Color coloreRaycast)
    {
        bool haColpito = Physics.Raycast(origine, direzione, out infoColpo, distanza, maschera, queryTriggerInteraction);

        if (visualizzaRaycast)
        {
            Color coloreDebug = haColpito ? coloreRaycast : new Color(coloreRaycast.r * 0.5f, coloreRaycast.g * 0.5f, coloreRaycast.b * 0.5f, 0.5f);
            float distanzaDebug = haColpito ? infoColpo.distance : (float.IsInfinity(distanza) ? 1000f : distanza);

            Debug.DrawRay(origine, direzione.normalized * distanzaDebug, coloreDebug, durataDebugScene);
        }


        return haColpito;
    }

    private static bool IsPortableSurface(Transform t)
    {
        return t.CompareTag("PortableSurface");
    }

}

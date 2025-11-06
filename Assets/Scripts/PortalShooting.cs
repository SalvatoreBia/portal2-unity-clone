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

    [Header("Debug")]
    [Tooltip("Mostra il raycast di piazzamento nella Scene View")]
    public bool visualizzaRaycast = true;
    [Tooltip("Durata in secondi per la linea in Scene View")]
    public float durataDebugScene = 1.0f;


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
        if (Input.GetMouseButtonDown(0))
        {
            TryPlace(ref _bluePortal, _blueMaterial, "BluePortalTag");
        }
        else if (Input.GetMouseButtonDown(1))
        {
            TryPlace(ref _orangePortal, _orangeMaterial, "OrangePortalTag");
        }

        // Enable portal mechanics if both portals are placed
        if (_bluePortal != null && _orangePortal != null)
        {
            PortalLogic bl = _bluePortal.GetComponent<PortalLogic>();
            PortalLogic ol = _orangePortal.GetComponent<PortalLogic>();

            bl.SetOtherPortal(_orangePortal, ol.GetSurfaceMaterial());
            ol.SetOtherPortal(_bluePortal, bl.GetSurfaceMaterial());


            bl.EnablePortal(true);
            ol.EnablePortal(true);
        }
    }


    // Check space for portals on horizontal surfaces (floors/ceilings)
    private (bool Success, float SuggestedOffset) CheckSpaceOnPlane(
        Vector3 hitpoint, Color raycastColor,
        Vector3 surfaceNormal, Vector3 axisDirection,
        float halfDimension, float correctionMultiplier)
    {
        const float tolerance = 0.001f;
        const float surfaceOffsetBuffer = 0.02f;

        float checkDistance = halfDimension + tolerance;
        Vector3 vectorTowardsSurface = -surfaceNormal;
        Vector3 originOfCheck = hitpoint + (surfaceNormal * surfaceOffsetBuffer);

        // Check along the plane axis
        if (!LanciaRaycastVisivo(originOfCheck, axisDirection, out RaycastHit hit1, checkDistance, hitMask, QueryTriggerInteraction.Collide, raycastColor))
        {
            // No obstacle until the edge. Check that there's still surface underneath at the edge.
            Vector3 edgePoint = originOfCheck + (axisDirection * checkDistance);
            if (LanciaRaycastVisivo(edgePoint, vectorTowardsSurface, out RaycastHit hit2, 0.3f, hitMask, QueryTriggerInteraction.Collide, raycastColor))
            {
                if (IsPortableSurface(hit2.transform))
                {
                    return (true, 0.0f);
                }
                return (false, 0.0f);
            }
            else
            {
                // Beyond the edge/overhang
                return (false, 0.0f);
            }
        }
        else
        {
            // There's an obstacle along the plane axis
            // Suggest an offset opposite to the obstacle
            float suggestedOffset = hit1.distance + (checkDistance * (-correctionMultiplier));
            return (false, suggestedOffset);
        }
    }
    
    private (bool Success, float CorrectCoordinate) CheckSpace(
        Vector3 hitpoint, Color raycastColor,
        Vector3 surfaceNormal, Vector3 checkDirection,
        float correctionMultiplier, bool isVertical)
    {
        const float tolerance = 0.001f;
        const float surfaceOffsetBuffer = 0.02f;

        float portalDimension = isVertical ? portalHeight : portalWidth;
        float halfDimension = portalDimension / 2.0f;

        float checkDistance = halfDimension + tolerance;
        Vector3 vectorTowardsSurface = -surfaceNormal; 
        Vector3 originOfCheck = hitpoint + (surfaceNormal * surfaceOffsetBuffer);

        // Check in the given direction
        if (!LanciaRaycastVisivo(originOfCheck, checkDirection, out RaycastHit hit1, checkDistance, hitMask, QueryTriggerInteraction.Collide, raycastColor))
        {
            // No hit, there's space. Check that there's a wall behind the edge.
            Vector3 edgePoint = originOfCheck + (checkDirection * checkDistance);

            if (LanciaRaycastVisivo(edgePoint, vectorTowardsSurface, out RaycastHit hit2, 0.3f, hitMask, QueryTriggerInteraction.Collide, raycastColor))
            {
                // Is it a suitable surface for portals?
                if (IsPortableSurface(hit2.transform))
                {
                    // Original coordinate is fine
                    float originalCoordinate = isVertical ? hitpoint.y : hitpoint.x;
                    return (true, originalCoordinate);
                }
                return (false, 0.0f);
            }
            else
            {
                // No wall (e.g., overhang, edge)
                return (false, 0.0f);
            }
        }
        else
        {
            // Hit something, not enough space
            // Calculate the correct coordinate to "shift" the portal
            float hitCoordinate = isVertical ? hit1.point.y : hit1.point.x;
            float correctCoordinate = hitCoordinate + (checkDistance * (-correctionMultiplier));

            return (false, correctCoordinate);
        }
    }
    
    

    /// Applica lo snapping basato sul Minimum Penetration Vector (MPV).
    /// Ritorna (hasConflict, snappedPosition)
    private (bool, Vector3) ApplyPortalSnapping(Vector3 newPosition, Quaternion newRotation, GameObject existingPortal)
    {
        if (existingPortal == null)
            return (false, newPosition);

        // Ottieni informazioni del portale esistente
        Transform existingTransform = existingPortal.transform;
        Vector3 existingPos = existingTransform.position;
        Quaternion existingRot = existingTransform.rotation;

        // Verifica se i portali sono sullo stesso piano (stessa superficie)
        Vector3 existingForward = existingRot * Vector3.forward;
        Vector3 newForward = newRotation * Vector3.forward;
        
        // Se i portali non sono paralleli (differente orientamento), non c'è conflitto
        float parallelDot = Vector3.Dot(existingForward, newForward);
        if (Mathf.Abs(parallelDot) < 0.99f)
        {
            return (false, newPosition);
        }

        // Se i portali sono su piani paralleli ma distanti, non c'è conflitto
        Vector3 toNew = newPosition - existingPos;
        float distanceFromPlane = Mathf.Abs(Vector3.Dot(toNew, existingForward));
        if (distanceFromPlane > 0.5f)
        {
            return (false, newPosition);
        }

        // I portali sono sullo stesso piano. Calcoliamo le coordinate locali 2D.
        Vector3 existingUp = existingRot * Vector3.up;
        Vector3 existingRight = existingRot * Vector3.right;

        // Proietta la differenza sul piano del portale esistente
        Vector3 delta = newPosition - existingPos;
        float deltaX = Vector3.Dot(delta, existingRight);  // Distanza lungo l'asse orizzontale
        float deltaY = Vector3.Dot(delta, existingUp);      // Distanza lungo l'asse verticale

        // Calcola le penetrazioni secondo la logica MPV
        float penetrationX = portalWidth - Mathf.Abs(deltaX);
        float penetrationY = portalHeight - Mathf.Abs(deltaY);

        // Verifica se c'è un conflitto (sovrapposizione su entrambi gli assi)
        if (penetrationX <= 0f || penetrationY <= 0f)
        {
            return (false, newPosition); // Nessun conflitto
        }

        // C'è un conflitto! Applica lo snap lungo l'asse di minima penetrazione
        Debug.Log($"Conflitto rilevato! PenetrationX={penetrationX}, PenetrationY={penetrationY}");

        // *** CORREZIONE: Preserva l'offset Z (depth) ***
        float deltaZ = Vector3.Dot(delta, existingForward);
        
        Vector3 snappedPosition;

        if (penetrationX < penetrationY)
        {
            // Snap orizzontale (zone L/R)
            float signX = Mathf.Sign(deltaX);
            if (Mathf.Approximately(deltaX, 0f))
            {
                signX = 1f; // Default a destra se esattamente al centro
            }
            
            float correctedDeltaX = signX * portalWidth;
            
            // RICOSTRUISCI la posizione usando la X corretta + la Y e Z originali
            snappedPosition = existingPos +
                             (existingRight * correctedDeltaX) +
                             (existingUp * deltaY) +
                             (existingForward * deltaZ);
            
            Debug.Log($"Snap orizzontale: deltaX={deltaX}, signX={signX}, correctedDeltaX={correctedDeltaX}");
        }
        else
        {
            // Snap verticale (zone U/D)
            float signY = Mathf.Sign(deltaY);
            if (Mathf.Approximately(deltaY, 0f))
            {
                signY = 1f; // Default su se esattamente al centro
            }
            
            float correctedDeltaY = signY * portalHeight;
            
            // RICOSTRUISCI la posizione usando la Y corretta + la X e Z originali
            snappedPosition = existingPos +
                             (existingRight * deltaX) +
                             (existingUp * correctedDeltaY) +
                             (existingForward * deltaZ);
            
            Debug.Log($"Snap verticale: deltaY={deltaY}, signY={signY}, correctedDeltaY={correctedDeltaY}");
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


    void TryPlace(ref GameObject portalRef, Material portalMaterial, string portalTag)
    {
        Vector3 point = new Vector3(_camera.pixelWidth * 0.5f, _camera.pixelHeight * 0.5f, 0);
        Ray ray = _camera.ScreenPointToRay(point);

        if (!LanciaRaycastVisivo(ray.origin, ray.direction, out RaycastHit hit, Mathf.Infinity, hitMask, QueryTriggerInteraction.Collide, Color.white))
        {
            return;
        }

        if (!IsPortableSurface(hit.transform))
        {
            return;
        }

        Vector3 hitSurfaceNormal = hit.normal;
        Vector3 up;

        // Check if surface is a wall (vertical) or horizontal (floor/ceiling) doing the dot product with the world up vector, if 0 then the two are perpendicular - wall
        float dotProduct = Mathf.Abs(Vector3.Dot(hitSurfaceNormal, Vector3.up));
        bool isWall = dotProduct < 0.1f;

        float correctY = hit.point.y;
        float correctX = hit.point.x;

        if (isWall)
        {
            // Wall placement
            Vector3 wallRight = Vector3.Cross(Vector3.up, hitSurfaceNormal).normalized;
            Vector3 wallLeft = -wallRight;

            var checkDown = CheckSpace(hit.point, Color.red, hitSurfaceNormal, Vector3.down, -1.0f, true);
            var checkUp = CheckSpace(hit.point, Color.green, hitSurfaceNormal, Vector3.up, 1.0f, true);
            var checkLeft = CheckSpace(hit.point, Color.blue, hitSurfaceNormal, wallLeft, -1.0f, false);
            var checkRight = CheckSpace(hit.point, Color.yellow, hitSurfaceNormal, wallRight, 1.0f, false);

            // Determine vertical position
            if (checkUp.Success && checkDown.Success)
            {
                correctY = checkDown.CorrectCoordinate;
            }
            else if (!checkUp.Success)
            {
                correctY = checkUp.CorrectCoordinate;
            }
            else if (!checkDown.Success)
            {
                correctY = checkDown.CorrectCoordinate;
            }
            else
            {
                return; // Not enough vertical space
            }

            // Determine horizontal position
            if (checkLeft.Success && checkRight.Success)
            {
                correctX = hit.point.x;
            }
            else if (!checkLeft.Success)
            {
                correctX = checkLeft.CorrectCoordinate;
            }
            else if (!checkRight.Success)
            {
                correctX = checkRight.CorrectCoordinate;
            }
            else
            {
                return; // Not enough horizontal space
            }

            up = Vector3.up;
        }
        else
        {
            // Horizontal surface placement (floor/ceiling)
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

            var checkUPos = CheckSpaceOnPlane(hit.point, Color.green, surfaceNormal, uAxis, halfHeight, -1.0f);
            var checkUNeg = CheckSpaceOnPlane(hit.point, Color.red, surfaceNormal, -uAxis, halfHeight, 1.0f);
            var checkRPos = CheckSpaceOnPlane(hit.point, Color.yellow, surfaceNormal, rAxis, halfWidth, -1.0f);
            var checkRNeg = CheckSpaceOnPlane(hit.point, Color.blue, surfaceNormal, -rAxis, halfWidth, 1.0f);

            // Determine offset along U axis
            float offsetAlongU = 0f;
            if (checkUPos.Success && checkUNeg.Success)
            {
                offsetAlongU = 0f;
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
                return; // Not enough space
            }

            // Determine offset along R axis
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
                return; // Not enough space
            }

            up = this.transform.forward;

            Vector3 correctedOnPlane = hit.point + (uAxis * offsetAlongU) + (rAxis * offsetAlongR);
            correctY = correctedOnPlane.y;
            correctX = correctedOnPlane.x;
            hit.point = correctedOnPlane;
        }

        Quaternion rotation = Quaternion.LookRotation(hitSurfaceNormal, up);

        Vector3 correctedHitPoint = hit.point;
        if (isWall)
        {
            correctedHitPoint.y = correctY;
            correctedHitPoint.x = correctX;
        }

        Vector3 position = correctedHitPoint + hitSurfaceNormal * surfaceOffset;

        // Applica lo snapping se c'è un conflitto con l'altro portale
        GameObject otherPortal = (portalTag == "BluePortalTag") ? _orangePortal : _bluePortal;
        var (hasConflict, snappedPosition) = ApplyPortalSnapping(position, rotation, otherPortal);
        
        if (hasConflict)
        {
            Debug.Log($"Snapping applicato! Posizione originale: {position}, Nuova posizione: {snappedPosition}");
            position = snappedPosition;
            
            // Verifica che la posizione snappata non causi ancora sovrapposizione
            // (potrebbe accadere in casi estremi)
            if (CheckPortalOverlap(position, rotation, otherPortal))
            {
                Debug.LogWarning("Anche dopo lo snapping c'è sovrapposizione. Piazzamento annullato.");
                return;
            }
        }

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

        portalRef.transform.SetParent(hit.transform, true);

        logic.AdjustTriggerSize();
    }

    private void GetPortalDimensionsFromPrefab()
    {
        if (_portalPrefab == null)
        {
            Debug.LogError("Portal Prefab not assigned in PortalShooting!");
            portalHeight = 3.0f;
            portalWidth = 2.0f;
            portalDepth = 0.2f;
            return;
        }

        Vector3 prefabScale = _portalPrefab.transform.localScale;

        // Read dimensions from BoxCollider
        BoxCollider collider = _portalPrefab.GetComponentInChildren<BoxCollider>();
        if (collider != null)
        {
            portalHeight = collider.size.y * prefabScale.y;
            portalWidth = collider.size.x * prefabScale.x;
            portalDepth = collider.size.z * prefabScale.z;
        }
        else
        {
            portalHeight = 3.0f;
            portalWidth = 2.0f;
            portalDepth = 0.2f;
        }

        // Calculate actual bounds including the frame/border
        GameObject temp = null;
        try
        {
            temp = Instantiate(_portalPrefab);
            temp.SetActive(false);
            temp.transform.position = Vector3.zero;
            temp.transform.rotation = Quaternion.identity;

            Renderer[] rends = temp.GetComponentsInChildren<Renderer>(true);
            if (rends != null && rends.Length > 0)
            {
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
            }
        }
        catch (Exception e)
        {
            Debug.LogWarning("Unable to measure prefab renderers: " + e.Message);
        }
        finally
        {
            if (temp != null)
            {
                Destroy(temp);
            }
        }

        Debug.Log($"Portal dimensions - H:{portalHeight} W:{portalWidth} D:{portalDepth}");
        Debug.Log($"Portal frame thickness - X:{portalFrameThicknessX} Y:{portalFrameThicknessY} Z:{portalFrameThicknessZ}");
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

    void OnGUI()
    {
        int size = 32;
        float posX = _camera.pixelWidth / 2f - size / 4f;
        float posY = _camera.pixelHeight / 2f - size / 2f;
        GUI.Label(new Rect(posX, posY, size, size), "+");
    }




    public bool LanciaRaycastVisivo(Vector3 origine, Vector3 direzione, out RaycastHit infoColpo, float distanza, LayerMask maschera, QueryTriggerInteraction queryTriggerInteraction, Color coloreRaycast)
    {
        bool haColpito = Physics.Raycast(origine, direzione, out infoColpo, distanza, maschera, queryTriggerInteraction);

        if (visualizzaRaycast)
        {
            Color coloreDebug = coloreRaycast;
            float distanzaDebug;

            if (haColpito)
            {
                distanzaDebug = infoColpo.distance;
            }
            else
            {
                coloreDebug = new Color(coloreRaycast.r * 0.5f, coloreRaycast.g * 0.5f, coloreRaycast.b * 0.5f, 0.5f);
                distanzaDebug = distanza;
            }

            if (float.IsInfinity(distanzaDebug))
            {
                distanzaDebug = 1000f;
            }

            Debug.DrawRay(origine, direzione.normalized * distanzaDebug, coloreDebug, durataDebugScene);
        }

        return haColpito;
    }


    private static bool IsPortableSurface(Transform t)
    {
        return t.CompareTag("PortableSurface");
    }

}

using System;
using UnityEngine;

/// <summary>
/// Algoritmo di piazzamento del portale sulla superficie.
///
/// Il piazzamento segue questi passi:
///   1. ProcessPortalHit: determina l'orientamento (muro, pavimento, soffitto)
///      e avvia il fitting + risoluzione overlap.
///   2. TryFitPortalOnSurface: loop iterativo (max 3 passate) che corregge la posizione
///      per rientrare nella superficie, gestendo bordi, spigoli e tight-fit.
///   3. CheckSpaceUnified: lancia N raggi in una direzione per trovare ostacoli
///      o bordi della superficie, e calcola l'offset di correzione necessario.
///   4. DetermineOffset: decide la correzione finale combinando i risultati
///      delle due direzioni opposte di un asse.
///   5. IsPortalFullySupported / CheckSupportPoint: verifica finale che tutti
///      i bordi del portale siano appoggiati su una PortableSurface.
/// </summary>
public partial class PortalShooting
{
    /// <summary>
    /// Entry point chiamato da PortalProjectile quando il proiettile colpisce una superficie.
    /// Gestisce: determinazione orientamento, fitting, overlap, e infine istanziazione.
    /// </summary>
    public bool ProcessPortalHit(RaycastHit hit, Material portalMaterial, string portalColor)
    {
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
            // Su un muro: Up è sempre Vector3.up, Right è il cross col muro
            portalUp = Vector3.up;
            portalRight = Vector3.Cross(Vector3.up, hitSurfaceNormal).normalized;
        }
        else
        {
            // Su pavimento/soffitto: l'Up del portale si calcola proiettando il forward
            // del giocatore sulla superficie, con snap angolare per allineamento pulito.
            // Se il giocatore guarda esattamente perpendicolare alla superficie,
            // usiamo il forward globale come riferimento.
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

        // Primo tentativo: piazza nel punto di impatto
        bool fitSuccess = TryFitPortalOnSurface(hit.point, hitSurfaceNormal, portalUp, portalRight, ref correctedHitPoint, hit.transform);

        if (!fitSuccess && !isWall)
        {
            // Secondo tentativo con rotazione di 90°: scambia Up e Right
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
            if (!ResolveOverlap(hitSurfaceNormal, portalUp, portalRight, rotation, otherPortal, ref finalPos, hit.transform))
            {
                return false;
            }
        }

        InstantiatePortal(finalPos, rotation, portalColor, portalMaterial, hit.transform);
        return true;
    }

    // ──────────────────────────────────────────────
    //  CheckSpaceUnified: controllo spazio per asse
    // ──────────────────────────────────────────────

    /// <summary>
    /// Lancia una serie di raggi paralleli lungo un asse (es. "alto" o "destra")
    /// per verificare se c'è spazio sufficiente per il portale.
    ///
    /// I raggi partono dal centro del portale, distribuiti lungo l'asse perpendicolare.
    /// Se un raggio colpisce un ostacolo (spigolo, muro adiacente) → calcola l'offset
    /// per spostare il portale. Se un raggio NON colpisce la superficie di supporto
    /// al suo estremo → il portale sporge dal bordo e va spostato.
    /// </summary>
    private PlacementResult CheckSpaceUnified(
    Vector3 origin, Color raycastColor,
    Vector3 surfaceNormal, Vector3 checkDirection,
    float directionSign, bool isVerticalAxis, 
    Transform originalSurface, string sideName = "")
    {
        float checkDimension = isVerticalAxis ? portalHeight : portalWidth;
        float halfCheckDimension = checkDimension / 2.0f;
        float checkDistance = halfCheckDimension + TOLERANCE;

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
                // Nessun ostacolo → controlla se il bordo è ancora supportato dalla superficie
                Vector3 edgePoint = rayOrigin + (checkDirection * checkDistance);

                bool hitSupport = LanciaRaycastVisivo(edgePoint, vectorTowardsSurface, out RaycastHit edgeHit, EDGE_CHECK_DISTANCE, hitMask, QueryTriggerInteraction.Collide, raycastColor);

                // Il muro manca se non colpisce nulla OPPURE colpisce una superficie diversa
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

        if (!hasObstacle && hasWall)
        {
            return new PlacementResult(true, 0f);
        }

        // Calcolo dell'offset di correzione:
        // directionSign +1 (UP/RIGHT) → sposta in negativo, directionSign -1 (DOWN/LEFT) → sposta in positivo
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

    // ──────────────────────────────────────────────
    //  DetermineOffset: combinazione dei risultati
    // ──────────────────────────────────────────────

    /// <summary>
    /// Dati i risultati di CheckSpaceUnified nelle due direzioni opposte di un asse
    /// (es. alto+basso, o destra+sinistra), decide l'offset di correzione:
    ///   - Entrambi liberi → 0 (nessuna correzione)
    ///   - Uno bloccato → usa quell'offset
    ///   - Entrambi bloccati → se la somma è piccola (tight fit), centra; altrimenti NaN (impossibile)
    /// </summary>
    private float DetermineOffset(PlacementResult checkPos, PlacementResult checkNeg, string axisName = "")
    {
        if (checkPos.Success && checkNeg.Success)
        {
            return 0f;
        }
        
        if (!checkPos.Success && checkNeg.Success)
        {
            return checkPos.CorrectionOffset;
        }
        
        if (checkPos.Success && !checkNeg.Success)
        {
            return checkNeg.CorrectionOffset;
        }
        
        // Ostacoli da ENTRAMBI i lati: tight fit o impossibile
        float totalCorrection = Mathf.Abs(checkPos.CorrectionOffset) + Mathf.Abs(checkNeg.CorrectionOffset);
        if (totalCorrection <= TIGHT_FIT_THRESHOLD)
        {
            return (checkPos.CorrectionOffset + checkNeg.CorrectionOffset) * 0.5f;
        }

        return float.NaN;
    }

    // ──────────────────────────────────────────────
    //  TryFitPortalOnSurface: loop iterativo
    // ──────────────────────────────────────────────

    /// <summary>
    /// Cerca una posizione valida per il portale sulla superficie, partendo dal punto di impatto.
    ///
    /// Funziona come un risolutore a 3 iterazioni:
    ///   - Ad ogni passo, controlla lo spazio in alto/basso e destra/sinistra.
    ///   - Se serve una correzione, la applica e ripete.
    ///   - CASO 1: posizione stabile → esce con successo.
    ///   - CASO 2 (spigolo): entrambi gli assi bloccati → snappa all'angolo
    ///     lanciando raggi dalla superficie per trovare il bordo.
    ///   - CASO 3 (scorrimento normale): applica gli offset validi e continua.
    /// </summary>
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
            // 1. Controlli dalla posizione attuale
            checkDown = CheckSpaceUnified(currentHitPoint, Color.red, surfaceNormal, -portalUp, -1.0f, true, originalSurface, "basso");
            checkUp = CheckSpaceUnified(currentHitPoint, Color.green, surfaceNormal, portalUp, 1.0f, true, originalSurface, "alto");
            checkLeft = CheckSpaceUnified(currentHitPoint, Color.blue, surfaceNormal, -portalRight, -1.0f, false, originalSurface, "sinistra");
            checkRight = CheckSpaceUnified(currentHitPoint, Color.yellow, surfaceNormal, portalRight, 1.0f, false, originalSurface, "destra");

            // 2. Offset necessari per asse
            offsetY = DetermineOffset(checkUp, checkDown, "Asse Verticale (Y)");
            offsetX = DetermineOffset(checkRight, checkLeft, "Asse Orizzontale (X)");

            isY_Squeezed = float.IsNaN(offsetY);
            isX_Squeezed = float.IsNaN(offsetX);
            Vector3 offsetThisIteration = Vector3.zero;
            Vector3 puntoDiPartenza;
            Vector3 puntoDiPartenzaSu, puntoDiPartenzaGiu, puntoDiPartenzaSinistra, puntoDiPartenzaDestra;

            // 3. Analisi dei casi

            // CASO 1: posizione stabile (offset residui trascurabili)
            if (!isY_Squeezed && !isX_Squeezed && Mathf.Abs(offsetX) <= TOLERANCE && Mathf.Abs(offsetY) <= TOLERANCE)
            {
                foundStablePosition = true;
                break;
            }
            
            // CASO 2: SPIGOLO — entrambi gli assi sono schiacciati.
            // Lancia raggi dalla superficie per trovare dove finisce il bordo
            // e snappa il portale all'angolo.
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

                currentHitPoint += offsetThisIteration*1.001f;
                foundStablePosition = true;
                break; 
            }

            // CASO 3: scorrimento normale — applica gli offset validi e ripeti
            if (!isY_Squeezed)
            {
                offsetThisIteration += portalUp * offsetY;
            }
            
            if (!isX_Squeezed)
            {
                offsetThisIteration += portalRight * offsetX;
            }
            
            currentHitPoint += offsetThisIteration;
            
        } // Fine loop
        
        // Controllo finale di supporto completo
        if (foundStablePosition)
        {
            correctedHitPoint = currentHitPoint;
            if (!IsPortalFullySupported(correctedHitPoint, surfaceNormal, portalUp, portalRight))
            {
                return false;
            }
            return true;
        }
        else
        {
            return false;
        }
    }

    // ──────────────────────────────────────────────
    //  Verifica supporto completo
    // ──────────────────────────────────────────────

    /// <summary>
    /// Verifica che tutti e 4 i lati del portale siano appoggiati sulla superficie.
    /// Lancia raysPerSide raggi lungo ogni lato, verso la superficie (-normal).
    /// Se anche un solo raggio non colpisce una PortableSurface, il portale non è supportato.
    /// </summary>
    private bool IsPortalFullySupported(Vector3 center, Vector3 surfaceNormal, Vector3 portalUp, Vector3 portalRight)
    {
        float halfHeight = portalHeight / 2f;
        float halfWidth = portalWidth / 2f;

        Vector3 topLeft = center + (portalUp * halfHeight) - (portalRight * halfWidth);
        Vector3 topRight = center + (portalUp * halfHeight) + (portalRight * halfWidth);
        Vector3 bottomLeft = center - (portalUp * halfHeight) - (portalRight * halfWidth);
        Vector3 bottomRight = center - (portalUp * halfHeight) + (portalRight * halfWidth);

        Vector3 checkDirection = -surfaceNormal;
        float checkDistance = EDGE_CHECK_DISTANCE + SURFACE_OFFSET_BUFFER;
        Vector3 rayOriginOffset = surfaceNormal * SURFACE_OFFSET_BUFFER;

        Color supportCheckColor = Color.cyan;

        // Lati orizzontali (superiore e inferiore)
        for (int i = 0; i < raysPerSide; i++)
        {
            float t = (float)i / (raysPerSide - 1);

            Vector3 topPoint = Vector3.Lerp(topLeft, topRight, t) + rayOriginOffset;
            if (!CheckSupportPoint(topPoint, checkDirection, checkDistance, supportCheckColor)) return false;

            Vector3 bottomPoint = Vector3.Lerp(bottomLeft, bottomRight, t) + rayOriginOffset;
            if (!CheckSupportPoint(bottomPoint, checkDirection, checkDistance, supportCheckColor)) return false;
        }

        // Lati verticali (sinistro e destro)
        for (int i = 0; i < raysPerSide; i++)
        {
            float t = (float)i / (raysPerSide - 1);

            Vector3 leftPoint = Vector3.Lerp(bottomLeft, topLeft, t) + rayOriginOffset;
            if (!CheckSupportPoint(leftPoint, checkDirection, checkDistance, supportCheckColor)) return false;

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
}

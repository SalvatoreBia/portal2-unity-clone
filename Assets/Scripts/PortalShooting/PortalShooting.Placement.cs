using System;
using UnityEngine;

/// <summary>
/// Portal placement algorithm with iterative fitting.
/// </summary>
public partial class PortalShooting
{
    /// <summary>
    /// Entry point called by PortalProjectile when projectile hits a surface.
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
            // Wall: Up is always Vector3.up, Right is cross product
            portalUp = Vector3.up;
            portalRight = Vector3.Cross(Vector3.up, hitSurfaceNormal).normalized;
        }
        else
        {
            // Floor/ceiling: portal Up projects player forward onto surface with angular snapping.
            // If player looks perpendicular, use global forward as reference.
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

        // First attempt: place at hit point
        bool fitSuccess = TryFitPortalOnSurface(hit.point, hitSurfaceNormal, portalUp, portalRight, ref correctedHitPoint, hit.transform);

        if (!fitSuccess && !isWall)
        {
            // Second attempt with 90° rotation: swap Up and Right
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
    //  CheckSpaceUnified: space checking per axis
    // ──────────────────────────────────────────────

    /// <summary>
    /// Cast parallel rays along an axis to check portal clearance.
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

            if (CastVisualRaycast(rayOrigin, checkDirection, out RaycastHit hit, checkDistance, hitMask, QueryTriggerInteraction.Collide, raycastColor))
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
                // No obstacle → check if edge is still supported
                Vector3 edgePoint = rayOrigin + (checkDirection * checkDistance);

                bool hitSupport = CastVisualRaycast(edgePoint, vectorTowardsSurface, out RaycastHit edgeHit, EDGE_CHECK_DISTANCE, hitMask, QueryTriggerInteraction.Collide, raycastColor);

                // Wall missing if nothing hit OR different surface hit
                if (!hitSupport || edgeHit.transform != originalSurface)
                {
                    hasWall = false;
                    Vector3 checkDistanceFromBorder = edgePoint + (vectorTowardsSurface * EDGE_CHECK_DISTANCE);
                    CastVisualRaycast(checkDistanceFromBorder, -checkDirection, out RaycastHit borderHit, checkDistance, hitMask, QueryTriggerInteraction.Collide, raycastColor);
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

        // Correction offset: +1 (UP/RIGHT) → shift negative, -1 (DOWN/LEFT) → shift positive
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
    //  DetermineOffset: combine results
    // ──────────────────────────────────────────────

    /// <summary>
    /// Combine checks: both clear → 0, one blocked → use offset, both → tight fit or fail.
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
        
        // Obstacles from BOTH sides: tight fit or impossible
        float totalCorrection = Mathf.Abs(checkPos.CorrectionOffset) + Mathf.Abs(checkNeg.CorrectionOffset);
        if (totalCorrection <= TIGHT_FIT_THRESHOLD)
        {
            return (checkPos.CorrectionOffset + checkNeg.CorrectionOffset) * 0.5f;
        }

        return float.NaN;
    }

    // ──────────────────────────────────────────────
    //  TryFitPortalOnSurface: iterative fitting
    // ──────────────────────────────────────────────

    /// <summary>
    /// Iteratively adjust portal position to fit on surface (max 3 passes).
    /// Handles edges, corners, and tight-fit scenarios.
    /// </summary>
    private bool TryFitPortalOnSurface(
    Vector3 hitPoint, Vector3 surfaceNormal, 
    Vector3 portalUp, Vector3 portalRight, 
    ref Vector3 correctedHitPoint, Transform originalSurface)
    {
        Vector3 currentHitPoint = hitPoint;
        const int MAX_ITERATIONS = 3;
        bool foundStablePosition = false;
        bool up, down, left, right;

        PlacementResult checkDown, checkUp, checkLeft, checkRight;

        float offsetY, offsetX;
        bool isY_Squeezed, isX_Squeezed;

        for (int i = 0; i < MAX_ITERATIONS; i++)
        {
            // 1. Checks from current position
            checkDown = CheckSpaceUnified(currentHitPoint, Color.red, surfaceNormal, -portalUp, -1.0f, true, originalSurface, "basso");
            checkUp = CheckSpaceUnified(currentHitPoint, Color.green, surfaceNormal, portalUp, 1.0f, true, originalSurface, "alto");
            checkLeft = CheckSpaceUnified(currentHitPoint, Color.blue, surfaceNormal, -portalRight, -1.0f, false, originalSurface, "left");
            checkRight = CheckSpaceUnified(currentHitPoint, Color.yellow, surfaceNormal, portalRight, 1.0f, false, originalSurface, "right");

            // 2. Offset necessari per asse
            offsetY = DetermineOffset(checkUp, checkDown, "Asse Verticale (Y)");
            offsetX = DetermineOffset(checkRight, checkLeft, "Asse Orizzontale (X)");

            isY_Squeezed = float.IsNaN(offsetY);
            isX_Squeezed = float.IsNaN(offsetX);
            Vector3 offsetThisIteration = Vector3.zero;
            Vector3 startPoint;
            Vector3 startPointUp, startPointDown, startPointLeft, startPointRight;

            // 3. Case analysis

            // CASE 1: stable position (negligible residual offsets)
            if (!isY_Squeezed && !isX_Squeezed && Mathf.Abs(offsetX) <= TOLERANCE && Mathf.Abs(offsetY) <= TOLERANCE)
            {
                foundStablePosition = true;
                break;
            }
            
            // CASE 2: CORNER — both axes squeezed. Cast rays from surface to find edge.
            if (isY_Squeezed && isX_Squeezed)
            {                
                startPointUp = currentHitPoint + portalUp * (portalHeight / 2f);
                startPointDown = currentHitPoint - portalUp * (portalHeight / 2f);
                startPointLeft = currentHitPoint - portalRight * (portalWidth / 2f);
                startPointRight = currentHitPoint + portalRight * (portalWidth / 2f);
                
                up = CastVisualRaycastDoubleDuration(startPointUp, -surfaceNormal, out _, 0.5f, hitMask, QueryTriggerInteraction.Collide, Color.magenta);
                down = CastVisualRaycastDoubleDuration(startPointDown, -surfaceNormal, out _, 0.5f, hitMask, QueryTriggerInteraction.Collide, Color.magenta);
                left = CastVisualRaycastDoubleDuration(startPointLeft, -surfaceNormal, out _, 0.5f, hitMask, QueryTriggerInteraction.Collide, Color.magenta);
                right = CastVisualRaycastDoubleDuration(startPointRight, -surfaceNormal, out _, 0.5f, hitMask, QueryTriggerInteraction.Collide, Color.magenta);

                if (!up)
                {
                    startPoint = startPointUp + (-surfaceNormal * EDGE_CHECK_DISTANCE);
                    CastVisualRaycastDoubleDuration(startPoint, -portalUp, out RaycastHit hitDown, 2.0f, hitMask, QueryTriggerInteraction.Collide, Color.magenta);
                    offsetThisIteration += -portalUp * hitDown.distance;
                }
                if (!down)
                {
                    startPoint = startPointDown + (-surfaceNormal * EDGE_CHECK_DISTANCE);
                    CastVisualRaycastDoubleDuration(startPoint, portalUp, out RaycastHit hitUp, 2.0f, hitMask, QueryTriggerInteraction.Collide, Color.magenta);
                    offsetThisIteration += portalUp * hitUp.distance;
                }
                if (!left)
                {
                    startPoint = startPointLeft + (-surfaceNormal * EDGE_CHECK_DISTANCE);
                    CastVisualRaycastDoubleDuration(startPoint, portalRight, out RaycastHit hitRight, 2.0f, hitMask, QueryTriggerInteraction.Collide, Color.magenta);
                    offsetThisIteration += portalRight * hitRight.distance;
                }
                if (!right)
                {
                    startPoint = startPointRight + (-surfaceNormal * EDGE_CHECK_DISTANCE);
                    CastVisualRaycastDoubleDuration(startPoint, -portalRight, out RaycastHit hitLeft, 2.0f, hitMask, QueryTriggerInteraction.Collide, Color.magenta);
                    offsetThisIteration += -portalRight * hitLeft.distance;
                }

                currentHitPoint += offsetThisIteration*1.001f;
                foundStablePosition = true;
                break; 
            }

            // CASE 3: normal slide — apply valid offsets and repeat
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
        
        // Final full support check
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
    /// Verify all portal edges are supported by PortableSurface.\n    /// Casts rays along each edge toward surface.\n    /// </summary>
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

        // Horizontal edges (top and bottom)
        for (int i = 0; i < raysPerSide; i++)
        {
            float t = (float)i / (raysPerSide - 1);

            Vector3 topPoint = Vector3.Lerp(topLeft, topRight, t) + rayOriginOffset;
            if (!CheckSupportPoint(topPoint, checkDirection, checkDistance, supportCheckColor)) return false;

            Vector3 bottomPoint = Vector3.Lerp(bottomLeft, bottomRight, t) + rayOriginOffset;
            if (!CheckSupportPoint(bottomPoint, checkDirection, checkDistance, supportCheckColor)) return false;
        }

        // Vertical edges (left and right)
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
        if (CastVisualRaycast(origin, direction, out RaycastHit hit, distance, hitMask, QueryTriggerInteraction.Collide, debugColor))
        {
            if (IsPortableSurface(hit.transform))
            {
                return true;
            }
        }
        return false;
    }
}

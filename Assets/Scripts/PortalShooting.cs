using UnityEngine;
using System;
using System.Collections;
using System.Collections.Generic;

/// <summary>
/// Handles the shooting and placement logic for portals, including surface validation,
/// snapping, and overlap resolution.
/// </summary>
public class PortalShooting : MonoBehaviour
{
    /// <summary>
    /// Result of a portal placement check, containing success status and necessary correction offset.
    /// </summary>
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
    [Tooltip("Shows the placement raycast in the Scene View.")]
    public bool showPlacementRaycasts = true;
    [Tooltip("Duration in seconds for the debug lines in Scene View.")]
    private const float debugLineDuration = 0.5f;

    [Header("Portal Gun Connection")]
    [SerializeField] private PortalGunAnimation _portalGunAnimation;
    [SerializeField] private PortalGunSway _portalGunSway;

    [Header("Portal Dimensions")]
    private float portalHeight;
    private float portalWidth;
    private float portalDepth;
    private float surfaceOffset;

    [HideInInspector] public float portalFrameThicknessX = 0f;
    [HideInInspector] public float portalFrameThicknessY = 0f;
    [HideInInspector] public float portalFrameThicknessZ = 0f;

    public float PortalHeight => portalHeight;
    public float PortalWidth => portalWidth;
    public float PortalDepth => portalDepth;

    private TeleportableObject _tpObject;
    private FPSInput _fpsInput;

    private Camera _camera;

    private bool _canPlacePortal = false;

    private const float TOLERANCE = 0.001f;
    private const float SURFACE_OFFSET_BUFFER = 0.02f;
    private const float PLANE_THRESHOLD = 0.5f;
    private const float PARALLEL_DOT_THRESHOLD = 0.99f;
    private const float PERPENDICULAR_DOT_THRESHOLD = 0.1f;
    private const float EDGE_CHECK_DISTANCE = 0.3f;
    private const float MIN_PORTAL_SPACING = 0.3f;
    private const float TIGHT_FIT_THRESHOLD = 0.05f;

    /// <summary>
    /// Checks if the player is currently allowed to shoot portals (not inside a portal or emancipation grill).
    /// </summary>
    private bool CanShootPortals()
    {
        PlayerTeleportStrategy ps = (PlayerTeleportStrategy)_tpObject.GetStrategy();
        return !ps.IsOnPortalSurface() && !_fpsInput.IsOnEmancipationGrill();
    }
    
    /// <summary>
    /// Checks if two vectors are approximately parallel.
    /// </summary>
    private bool AreVectorsParallel(Vector3 a, Vector3 b)
    {
        float dot = Vector3.Dot(a.normalized, b.normalized);
        return Mathf.Abs(dot) > PARALLEL_DOT_THRESHOLD;
    }

    /// <summary>
    /// Checks if two vectors are approximately perpendicular.
    /// </summary>
    private bool AreVectorsPerpendicular(Vector3 a, Vector3 b)
    {
        float dot = Vector3.Dot(a.normalized, b.normalized);
        return Mathf.Abs(dot) < PERPENDICULAR_DOT_THRESHOLD;
    }

    /// <summary>
    /// Launches a raycast and draws it in the Scene View if debugging is enabled.
    /// </summary>
    public bool LaunchVisualRaycast(
        Vector3 origin, Vector3 direction, 
        out RaycastHit hitInfo, float distance, 
        LayerMask mask, QueryTriggerInteraction queryTriggerInteraction, 
        Color rayColor, float rayDuration = debugLineDuration)
    {
        bool hit = Physics.Raycast(origin, direction, out hitInfo, distance, mask, queryTriggerInteraction);

        if (showPlacementRaycasts)
        {
            Color debugColor = hit ? rayColor : new Color(rayColor.r * 0.5f, rayColor.g * 0.5f, rayColor.b * 0.5f, 0.5f);
            float debugDistance = hit ? hitInfo.distance : (float.IsInfinity(distance) ? 1000f : distance);

            Debug.DrawRay(origin, direction.normalized * debugDistance, debugColor, rayDuration);
        }

        return hit;
    }

    /// <summary>
    /// Launches a visual raycast with double the standard debug duration.
    /// </summary>
    public bool LaunchVisualRaycastDoubleDuration(
        Vector3 origin, Vector3 direction, 
        out RaycastHit hitInfo, float distance, 
        LayerMask mask, QueryTriggerInteraction queryTriggerInteraction, 
        Color rayColor, float rayDuration = debugLineDuration * 2f)
    {
        return LaunchVisualRaycast(origin, direction, out hitInfo, distance, mask, queryTriggerInteraction, rayColor, rayDuration);
    }

    /// <summary>
    /// Checks if a transform is tagged as a portable surface.
    /// </summary>
    private static bool IsPortableSurface(Transform t)
    {
        return t.CompareTag("PortableSurface");
    }

    /// <summary>
    /// Checks if a transform is tagged as an emancipated surface.
    /// </summary>
    private static bool IsEmancipatedSurface(Transform t)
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

    /// <summary>
    /// Initializes references to the camera, portal dimensions, and player components.
    /// </summary>
    void Start()
    {
        _camera = GetComponentInChildren<Camera>();
        GetPortalDimensionsFromPrefab();
        TryGetComponent(out _tpObject);
        TryGetComponent(out _fpsInput);
    }

    /// <summary>
    /// Handles portal placement requests and updates cross-portal links.
    /// Disables placement if the player is holding an object.
    /// </summary>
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

            if (Input.GetMouseButtonDown(0) || Input.GetMouseButtonDown(1))
            {
                if (!CanShootPortals())
                {
                    return; 
                }

                if (Input.GetMouseButtonDown(0))
                {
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




    /// <summary>
    /// Links the two portals together so they can reference each other for rendering and physics.
    /// </summary>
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

    /// <summary>
    /// Performs a raycast from the player's camera to determine if the crosshair is over a portal-compatible surface.
    /// Updates the UI crosshair state accordingly.
    /// </summary>
    private void CheckPortalPlacementAtCrosshair()
    {
        Vector3 point = new Vector3(_camera.pixelWidth * 0.5f, _camera.pixelHeight * 0.5f, 0);
        Ray ray = _camera.ScreenPointToRay(point);

        _canPlacePortal = false;

        if (Physics.Raycast(ray.origin, ray.direction, out RaycastHit hit, Mathf.Infinity, hitMask, QueryTriggerInteraction.Collide))
        {
            _canPlacePortal = IsPortableSurface(hit.transform);
        }

        if (_canPlacePortal && !CanShootPortals())
        {
            _canPlacePortal = false;
        }

        if (Managers.GameMenu != null)
        {
            Managers.GameMenu.SetCrosshairState(_canPlacePortal);
        }
    }

    /// <summary>
    /// Logic for handling a portal projectile impact. Validates the surface, determines the portal's orientation,
    /// and ensures it fits within the available space before instantiation.
    /// </summary>
    /// <param name="hit">Hit information from the projectile.</param>
    /// <param name="portalMaterial">Material to apply to the portal.</param>
    /// <param name="portalColor">"blue" or "orange" identifier.</param>
    /// <returns>True if the portal was successfully placed.</returns>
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
            portalUp = Vector3.up;
            portalRight = Vector3.Cross(Vector3.up, hitSurfaceNormal).normalized;
        }
        else
        {
            // For ceilings and floors, we determine 'up' by projecting the player's forward vector onto the surface.
            // If the aim is perfectly vertical, we default to the player's up vector.
            Vector3 playerProjectedUp = Vector3.ProjectOnPlane(this.transform.forward, hitSurfaceNormal).normalized;
            if (playerProjectedUp.sqrMagnitude < 0.001f)
            {
                playerProjectedUp = Vector3.ProjectOnPlane(this.transform.up, hitSurfaceNormal).normalized;
            }

            Vector3 referenceUp = Vector3.ProjectOnPlane(Vector3.forward, hitSurfaceNormal).normalized;
            if (referenceUp.sqrMagnitude < 0.001f)
            {
                referenceUp = Vector3.ProjectOnPlane(Vector3.right, hitSurfaceNormal).normalized;
            }

            float angle = Vector3.SignedAngle(referenceUp, playerProjectedUp, hitSurfaceNormal);
            float snappedAngle = Mathf.Round(angle / rotationSnapAngle) * rotationSnapAngle;

            portalUp = Quaternion.AngleAxis(snappedAngle, hitSurfaceNormal) * referenceUp;
            portalRight = Vector3.Cross(hitSurfaceNormal, portalUp).normalized;
        }

        bool fitSuccess = TryFitPortalOnSurface(hit.point, hitSurfaceNormal, portalUp, portalRight, ref correctedHitPoint, hit.transform);

        if (!fitSuccess && !isWall)
        {
            // Fallback: Try rotating the portal 90 degrees if it doesn't fit in the initial orientation.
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


    /// <summary>
    /// Checks a specific rectangular side of the portal for obstacles or lack of supporting surface.
    /// Suggestions correction offsets to push the portal into a valid placement zone.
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
        bool hasWall = true;

        for (int i = 0; i < raysPerSide; i++)
        {
            float t = (raysPerSide > 1) ? (i / (float)(raysPerSide - 1)) - 0.5f : 0f;
            Vector3 offset = perpAxis * (t * perpHalfDim * 2f);
            Vector3 rayOrigin = originOfCheck + offset;

            if (LaunchVisualRaycast(rayOrigin, checkDirection, out RaycastHit hit, checkDistance, hitMask, QueryTriggerInteraction.Collide, raycastColor))
            {
                hasObstacle = true;
                if (hit.distance < minObstacleDistance)
                {
                    minObstacleDistance = hit.distance;
                }
            }
            else
            {
                Vector3 edgePoint = rayOrigin + (checkDirection * checkDistance);

                bool hitSupport = LaunchVisualRaycast(edgePoint, vectorTowardsSurface, out RaycastHit edgeHit, EDGE_CHECK_DISTANCE, hitMask, QueryTriggerInteraction.Collide, raycastColor);

                if (!hitSupport || edgeHit.transform != originalSurface)
                {
                    hasWall = false;
                    Vector3 checkDistanceFromBorder = edgePoint + (vectorTowardsSurface * EDGE_CHECK_DISTANCE);
                    LaunchVisualRaycast(checkDistanceFromBorder, -checkDirection, out RaycastHit borderHit, checkDistance, hitMask, QueryTriggerInteraction.Collide, raycastColor);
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

    /// <summary>
    /// Calculates a snapped position for a new portal if it overlaps with an existing one.
    /// </summary>
    private (bool, Vector3) ApplyPortalSnapping(Vector3 newPosition, Quaternion newRotation, GameObject existingPortal)
    {
        if (existingPortal == null)
            return (false, newPosition);

        Transform existingTransform = existingPortal.transform;
        Vector3 existingPos = existingTransform.position;
        Quaternion existingRot = existingTransform.rotation;

        Vector3 existingForward = existingRot * Vector3.forward;
        Vector3 newForward = newRotation * Vector3.forward;

        if (!AreVectorsParallel(existingForward, newForward))
        {
            return (false, newPosition);
        }

        Vector3 toNew = newPosition - existingPos;
        float distanceFromPlane = Mathf.Abs(Vector3.Dot(toNew, existingForward));
        if (distanceFromPlane > PLANE_THRESHOLD)
        {
            return (false, newPosition);
        }

        Vector3 existingUp = existingRot * Vector3.up;
        Vector3 existingRight = existingRot * Vector3.right;

        Vector3 delta = newPosition - existingPos;
        float deltaX = Vector3.Dot(delta, existingRight);
        float deltaY = Vector3.Dot(delta, existingUp);
        float deltaZ = Vector3.Dot(delta, existingForward);

        float requiredDistanceX = portalWidth + MIN_PORTAL_SPACING;
        float requiredDistanceY = portalHeight + MIN_PORTAL_SPACING;

        float penetrationX = requiredDistanceX - Mathf.Abs(deltaX);
        float penetrationY = requiredDistanceY - Mathf.Abs(deltaY);

        if (penetrationX <= 0f || penetrationY <= 0f)
        {
            return (false, newPosition);
        }

        Vector3 snappedPosition;

        if (penetrationX < penetrationY)
        {
            float signX = (Mathf.Abs(deltaX) < 0.001f) ? 1f : Mathf.Sign(deltaX);
            float correctedDeltaX = signX * requiredDistanceX;

            snappedPosition = existingPos +
                             (existingRight * correctedDeltaX) +
                             (existingUp * deltaY) +
                             (existingForward * deltaZ);
        }
        else
        {
            float signY = (Mathf.Abs(deltaY) < 0.001f) ? 1f : Mathf.Sign(deltaY);
            float correctedDeltaY = signY * requiredDistanceY;

            snappedPosition = existingPos +
                             (existingRight * deltaX) +
                             (existingUp * correctedDeltaY) +
                             (existingForward * deltaZ);
        }

        return (true, snappedPosition);
    }

    /// <summary>
    /// Attempts to push a portal out of overlap with another portal, ensuring it remains on a valid supporting surface.
    /// </summary>
    private bool ResolveOverlap(Vector3 surfaceNormal, Vector3 portalUp, Vector3 portalRight, Quaternion newRot, GameObject existingPortal, ref Vector3 proposedPos, Transform originalSurface)
    {
        if (existingPortal == null) return false;

        Transform existingTr = existingPortal.transform;
        Vector3 existingForward = existingTr.forward;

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

        /// <summary>
        /// Local helper to test a specific candidate position for a portal.
        /// </summary>
        bool TryPosition(Vector3 testRawPos, out Vector3 fittedPos)
        {
            // IMPORTANT: Move the point back to the surface (removing the offset) before fitting.
            Vector3 testHitPoint = testRawPos - (surfaceNormal * surfaceOffset);
            
            // Preliminary check: is the point inside a wall? (Prevents TryFit from starting inside a collider)
            if (Physics.CheckSphere(testHitPoint + (surfaceNormal * 0.05f), 0.01f, hitMask, QueryTriggerInteraction.Collide))
            {
                 fittedPos = testRawPos;
                 return false;
            }

            if (TryFitPortalOnSurface(testHitPoint, surfaceNormal, portalUp, portalRight, ref testHitPoint, originalSurface))
            {
                fittedPos = testHitPoint + (surfaceNormal * surfaceOffset);
                // After fitting, ensure we haven't overlapped the existing portal again.
                if (!CheckPortalOverlap(fittedPos, newRot, existingPortal))
                {
                    return true;
                }
            }
            fittedPos = testRawPos;
            return false;
        }

        if (TryPosition(tryHorizontalFirst ? snapPosH : snapPosV, out bestPos))
        {
            proposedPos = bestPos;
            return true;
        }

        if (TryPosition(tryHorizontalFirst ? snapPosV : snapPosH, out bestPos))
        {
            proposedPos = bestPos;
            return true;
        }

        return false;
    }

    /// <summary>
    /// Checks if a proposed portal position and rotation overlaps with an existing portal.
    /// Uses 9-point sampling for overlap detection.
    /// </summary>
    private bool CheckPortalOverlap(Vector3 newPosition, Quaternion newRotation, GameObject existingPortal)
    {
        if (existingPortal == null)
            return false;

        Vector3[] newPortalPoints = GetPortal9Points(newPosition, newRotation);

        Transform existingTransform = existingPortal.transform;
        Vector3 existingPos = existingTransform.position;
        Quaternion existingRot = existingTransform.rotation;
        Vector3 existingForward = existingRot * Vector3.forward;
        Vector3 existingUp = existingRot * Vector3.up;
        Vector3 existingRight = existingRot * Vector3.right;

        float halfHeight = portalHeight / 2.0f;
        float halfWidth = portalWidth / 2.0f;

        foreach (Vector3 newPoint in newPortalPoints)
        {
            if (IsPointInPortalArea(newPoint, existingPos, existingUp, existingRight, existingForward, halfHeight, halfWidth))
            {
                return true;
            }
        }

        Vector3[] existingPortalPoints = GetPortal9Points(existingPos, existingRot);
        Vector3 newForward = newRotation * Vector3.forward;
        Vector3 newUp = newRotation * Vector3.up;
        Vector3 newRight = newRotation * Vector3.right;

        foreach (Vector3 existingPoint in existingPortalPoints)
        {
            if (IsPointInPortalArea(existingPoint, newPosition, newUp, newRight, newForward, halfHeight, halfWidth))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Calculates 9 control points for a portal (center, corners, and side midpoints) for spatial checks.
    /// </summary>
    private Vector3[] GetPortal9Points(Vector3 center, Quaternion rotation)
    {
        float halfHeight = portalHeight / 2.0f;
        float halfWidth = portalWidth / 2.0f;

        Vector3 up = rotation * Vector3.up;
        Vector3 right = rotation * Vector3.right;

        Vector3[] points = new Vector3[9];

        // 0: Center
        points[0] = center;

        // 1-4: Side midpoints
        points[1] = center + up * halfHeight;
        points[2] = center - up * halfHeight;
        points[3] = center - right * halfWidth;
        points[4] = center + right * halfWidth;

        // 5-8: Corners
        points[5] = center + up * halfHeight + right * halfWidth;
        points[6] = center + up * halfHeight - right * halfWidth;
        points[7] = center - up * halfHeight + right * halfWidth;
        points[8] = center - up * halfHeight - right * halfWidth;

        return points;
    }

    /// <summary>
    /// Checks if a world space point falls within the 2D bounding area of a portal on its surface plane.
    /// </summary>
    private bool IsPointInPortalArea(Vector3 pointToCheck, Vector3 portalCenter, Vector3 portalUp, Vector3 portalRight,
                                      Vector3 portalForward, float halfHeight, float halfWidth)
    {
        Vector3 toPoint = pointToCheck - portalCenter;
        float distanceFromPlane = Mathf.Abs(Vector3.Dot(toPoint, portalForward));

        const float planeThreshold = 0.5f;
        if (distanceFromPlane > planeThreshold)
            return false;

        float localY = Vector3.Dot(toPoint, portalUp);
        float localX = Vector3.Dot(toPoint, portalRight);

        return (Mathf.Abs(localY) <= halfHeight && Mathf.Abs(localX) <= halfWidth);
    }

    /// <summary>
    /// Determines the best correction offset given two placement results from opposite directions.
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

    /// <summary>
    /// Iteratively attempts to fit a portal within available space on a surface by applying offsets.
    /// Handles edge-snapping and ensures the portal is fully supported.
    /// </summary>
    private bool TryFitPortalOnSurface(
        Vector3 hitPoint, Vector3 surfaceNormal, 
        Vector3 portalUp, Vector3 portalRight, 
        ref Vector3 correctedHitPoint, Transform originalSurface)
    {
        Vector3 currentHitPoint = hitPoint;
        const int MAX_ITERATIONS = 3;
        bool foundStablePosition = false;

        for (int i = 0; i < MAX_ITERATIONS; i++)
        {
            PlacementResult checkDown = CheckSpaceUnified(currentHitPoint, Color.red, surfaceNormal, -portalUp, -1.0f, true, originalSurface, "bottom");
            PlacementResult checkUp = CheckSpaceUnified(currentHitPoint, Color.green, surfaceNormal, portalUp, 1.0f, true, originalSurface, "top");
            PlacementResult checkLeft = CheckSpaceUnified(currentHitPoint, Color.blue, surfaceNormal, -portalRight, -1.0f, false, originalSurface, "left");
            PlacementResult checkRight = CheckSpaceUnified(currentHitPoint, Color.yellow, surfaceNormal, portalRight, 1.0f, false, originalSurface, "right");

            float offsetY = DetermineOffset(checkUp, checkDown, "Vertical Axis (Y)");
            float offsetX = DetermineOffset(checkRight, checkLeft, "Horizontal Axis (X)");

            bool isY_Squeezed = float.IsNaN(offsetY);
            bool isX_Squeezed = float.IsNaN(offsetX);
            Vector3 offsetThisIteration = Vector3.zero;

            // 3. Analisi dei casi

            // CASO 1: 
            // Posizione stabile trovata (spazio libero o già corretto in iterazioni prec.)
            // Usiamo una tolleranza per accettare offset residui minimi (tight fit)
            if (!isY_Squeezed && !isX_Squeezed && Mathf.Abs(offsetX) <= TOLERANCE && Mathf.Abs(offsetY) <= TOLERANCE)
            {
                foundStablePosition = true;
                break;
            }
            
            if (isY_Squeezed && isX_Squeezed)
            {                
                Vector3 startPointUp = currentHitPoint + portalUp * (portalHeight / 2f);
                Vector3 startPointDown = currentHitPoint - portalUp * (portalHeight / 2f);
                Vector3 startPointLeft = currentHitPoint - portalRight * (portalWidth / 2f);
                Vector3 startPointRight = currentHitPoint + portalRight * (portalWidth / 2f);
                
                bool hitUp = LaunchVisualRaycastDoubleDuration(startPointUp, -surfaceNormal, out _, 0.5f, hitMask, QueryTriggerInteraction.Collide, Color.magenta);
                bool hitDown = LaunchVisualRaycastDoubleDuration(startPointDown, -surfaceNormal, out _, 0.5f, hitMask, QueryTriggerInteraction.Collide, Color.magenta);
                bool hitLeft = LaunchVisualRaycastDoubleDuration(startPointLeft, -surfaceNormal, out _, 0.5f, hitMask, QueryTriggerInteraction.Collide, Color.magenta);
                bool hitRight = LaunchVisualRaycastDoubleDuration(startPointRight, -surfaceNormal, out _, 0.5f, hitMask, QueryTriggerInteraction.Collide, Color.magenta);

                if (!hitUp)
                {
                    Vector3 anchor = startPointUp + (-surfaceNormal * EDGE_CHECK_DISTANCE);
                    LaunchVisualRaycastDoubleDuration(anchor, -portalUp, out RaycastHit hitCorrection, 2.0f, hitMask, QueryTriggerInteraction.Collide, Color.magenta);
                    offsetThisIteration += -portalUp * hitCorrection.distance;
                }
                if (!hitDown)
                {
                    Vector3 anchor = startPointDown + (-surfaceNormal * EDGE_CHECK_DISTANCE);
                    LaunchVisualRaycastDoubleDuration(anchor, portalUp, out RaycastHit hitCorrection, 2.0f, hitMask, QueryTriggerInteraction.Collide, Color.magenta);
                    offsetThisIteration += portalUp * hitCorrection.distance;
                }
                if (!hitLeft)
                {
                    Vector3 anchor = startPointLeft + (-surfaceNormal * EDGE_CHECK_DISTANCE);
                    LaunchVisualRaycastDoubleDuration(anchor, portalRight, out RaycastHit hitCorrection, 2.0f, hitMask, QueryTriggerInteraction.Collide, Color.magenta);
                    offsetThisIteration += portalRight * hitCorrection.distance;
                }
                if (!hitRight)
                {
                    Vector3 anchor = startPointRight + (-surfaceNormal * EDGE_CHECK_DISTANCE);
                    LaunchVisualRaycastDoubleDuration(anchor, -portalRight, out RaycastHit hitCorrection, 2.0f, hitMask, QueryTriggerInteraction.Collide, Color.magenta);
                    offsetThisIteration += -portalRight * hitCorrection.distance;
                }

                currentHitPoint += offsetThisIteration * 1.001f;
                foundStablePosition = true;
                break; 
            }

            if (!isY_Squeezed)
            {
                offsetThisIteration += portalUp * offsetY;
            }
            
            if (!isX_Squeezed)
            {
                offsetThisIteration += portalRight * offsetX;
            }
            
            currentHitPoint += offsetThisIteration;
        }
        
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

    /// <summary>
    /// Verifies that the entire portal area is covered by a portable surface.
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

        for (int i = 0; i < raysPerSide; i++)
        {
            float t = (float)i / (raysPerSide - 1);

            Vector3 topPoint = Vector3.Lerp(topLeft, topRight, t) + rayOriginOffset;
            if (!CheckSupportPoint(topPoint, checkDirection, checkDistance, supportCheckColor)) return false;

            Vector3 bottomPoint = Vector3.Lerp(bottomLeft, bottomRight, t) + rayOriginOffset;
            if (!CheckSupportPoint(bottomPoint, checkDirection, checkDistance, supportCheckColor)) return false;
        }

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

    /// <summary>
    /// Checks if a single point on the portal plane is supported by a valid surface.
    /// </summary>
    private bool CheckSupportPoint(Vector3 origin, Vector3 direction, float distance, Color debugColor)
    {
        if (LaunchVisualRaycast(origin, direction, out RaycastHit hit, distance, hitMask, QueryTriggerInteraction.Collide, debugColor))
        {
            if (IsPortableSurface(hit.transform))
            {
                return true;
            }
        }
        return false;
    }

    /// <summary>
    /// Instantiates the portal at the validated position and notifies relevant systems about the state change.
    /// </summary>
    private void InstantiatePortal(Vector3 position, Quaternion rotation, string portalColor, Material portalMaterial, Transform parent)
    {
        GameObject portalRef = Managers.Portal.GetPortal(portalColor);
        
        if (portalRef != null)
        {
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
        PortalLogic logic = portalRef.GetComponent<PortalLogic>();
        logic.AssignColor(portalMaterial);
        portalRef.transform.SetParent(parent, true);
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

    /// <summary>
    /// Extracts portal dimensions and frame thickness from the prefab's collider and children.
    /// </summary>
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

    /// <summary>
    /// Fallback values for portal dimensions if the prefab or its components are missing.
    /// </summary>
    private void SetDefaultPortalDimensions()
    {
        portalHeight = 3.0f;
        portalWidth = 2.0f;
        portalDepth = 0.2f;
        CalculateDefaultSurfaceOffset();
    }

    /// <summary>
    /// Spawns a temporary instance of the portal prefab to measure its visual bounds and calculate
    /// necessary surface offsets and frame thicknesses.
    /// </summary>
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

    /// <summary>
    /// Default surface offset based on portal depth.
    /// </summary>
    private void CalculateDefaultSurfaceOffset()
    {
        const float SURFACE_BUFFER = 0.01f;
        surfaceOffset = (portalDepth * 0.5f) + SURFACE_BUFFER;
    }

    /// <summary>
    /// Destroys both portals if they exist and resets manager references.
    /// </summary>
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

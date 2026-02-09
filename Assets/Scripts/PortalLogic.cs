using NUnit.Framework;
using UnityEngine;
using UnityEngine.SocialPlatforms;
using UnityEngine.UIElements;
using System.Collections.Generic;

/// <summary>
/// Core logic for portal behavior, handling rendering, state transitions, collision management, 
/// and coordinate transformations between linked portals.
/// </summary>
public class PortalLogic : MonoBehaviour
{
    /// <summary> The view camera used to capture the recursive portal view. </summary>
    private Camera _camera;
    /// <summary> The visual frame of the portal. </summary>
    [SerializeField] private GameObject _frame;
    /// <summary> The visual surface/quad where the portal view is rendered. </summary>
    [SerializeField] private GameObject _surface;

    /// <summary> Tracks whether the portal is currently functional. </summary>
    private bool _isActive;
    /// <summary> Reference to the portal this one is linked to. </summary>
    private GameObject _otherPortal;
    /// <summary> The material used when the portal is not active. </summary>
    private Material _portalMaterial;

    /// <summary> 
    /// Exposes the portal surface for coordinate calculations. 
    /// Returns the surface transform if assigned, otherwise the root transform.
    /// </summary>
    public Transform Surface => _surface != null ? _surface.transform : transform;

    /// <summary> Original projection matrix of the portal camera. </summary>
    private Matrix4x4 _originalProjection;
    /// <summary> The material of the linked portal's surface. </summary>
    private Material _otherPortalMaterial;
    /// <summary> The shared texture used to display the view captured by the camera. </summary>
    private RenderTexture renderTexture;

    /// <summary> Maximum recursion depth for rendering. </summary>
    public int recursionLimit = 5;
    /// <summary> Near clip plane threshold for the portal camera. </summary>
    public float nearClipLimit = 0.2f;
    /// <summary> Renderer component of the portal surface. </summary>
    private Renderer screenRenderer;

    /// <summary> Trigger collider used to disable wall collisions for passing objects. </summary>
    private BoxCollider _disableWallCollisionTrigger;
    /// <summary> Set of colliders currently ignoring collision with the portal's wall. </summary>
    private readonly HashSet<Collider> _ignoredColliders = new();
    /// <summary> Set of teleportable objects currently within the trigger volume. </summary>
    private readonly HashSet<TeleportableObject> _objectsInTrigger = new();

    /// <summary>
    /// Swaps the surface material back to the default inactive material.
    /// </summary>
    public void ResetSurfaceMaterial()
    {
        _surface.GetComponent<Renderer>().material = _portalMaterial;
    }

    /// <summary>
    /// Establishes a link with another portal.
    /// </summary>
    /// <param name="p">The target portal GameObject.</param>
    /// <param name="m">The target portal's surface material.</param>
    public void SetOtherPortal(GameObject p, Material m)
    {
        // If we are replacing the linked portal, force all objects in the trigger to "exit"
        bool wasReplaced = _otherPortal != null && _otherPortal != p;
        
        _otherPortal = p;
        _otherPortalMaterial = m;
        if (renderTexture != null && _otherPortalMaterial != null)
        {
            _otherPortalMaterial.SetTexture("_MainTex", renderTexture);
            _otherPortalMaterial.SetInt("displayMask", 1);
        }
        
        if (wasReplaced)
        {
            Debug.Log($"[PORTAL_LOGIC] Other portal was replaced for {name}. Forcing collision reset.");
            ResetIgnoredCollisions();
        }
    }

    /// <summary>
    /// Breaks the link with the currently connected portal and resets internal tracking state.
    /// </summary>
    public void ClearOtherPortal()
    {
        Debug.Log($"[PORTAL_LOGIC] ClearOtherPortal called on {name}. Forcing exit on {_objectsInTrigger.Count} objects and resetting collisions.");
        _otherPortal = null;
        _otherPortalMaterial = null;
        
        // Force exit on all TeleportableObjects currently in the trigger
        ForceExitAllObjectsInTrigger();
        
        // Notify all PortalTeleport components of the lost link to reset their state
        NotifyPortalTeleportsOfInvalidLink();
        
        ResetIgnoredCollisions();
    }
    
    /// <summary>
    /// Notifies all relevant teleportable objects that the portal link is no longer valid.
    /// </summary>
    private void NotifyPortalTeleportsOfInvalidLink()
    {
        try
        {
            // Find all TeleportableObjects in the scene that might be in our trigger
            TeleportableObject[] allTeleportables = Object.FindObjectsByType<TeleportableObject>(FindObjectsSortMode.None);
            foreach (var to in allTeleportables)
            {
                try
                {
                    if (to == null || !to) continue;
                    
                    ITeleportStrategy strategy = to.GetStrategy();
                    if (strategy is PlayerTeleportStrategy playerStrategy)
                    {
                        if (playerStrategy.IsOnPortalSurface())
                        {
                            // Check both source and destination portal references
                            if (playerStrategy.IsCurrentFromPortal(gameObject) || playerStrategy.IsCurrentToPortal(gameObject))
                            {
                                Debug.Log($"[PORTAL_LOGIC] Forcing player exit because this portal ({name}) lost its link.");
                                to.OnPortalExit();
                            }
                        }
                    }
                }
                catch (System.Exception) { }
            }
        }
        catch (System.Exception) { }
    }
    
    /// <summary>
    /// Clears the tracking list of objects in the trigger and forces them to trigger their exit logic.
    /// </summary>
    private void ForceExitAllObjectsInTrigger()
    {
        // Create a copy to avoid modification during iteration
        var objectsCopy = new List<TeleportableObject>(_objectsInTrigger);
        
        foreach (var to in objectsCopy)
        {
            try
            {
                if (to != null && to)
                {
                    Debug.Log($"[PORTAL_LOGIC] Forcing OnPortalExit on {to.gameObject.name} due to portal link change.");
                    to.OnPortalExit();
                }
            }
            catch (System.Exception) { }
        }
        
        _objectsInTrigger.Clear();
    }

    /// <summary>
    /// Safely retrieves the linked portal GameObject.
    /// </summary>
    /// <returns>The linked portal, or null if it is missing, destroyed, or inactive.</returns>
    public GameObject GetOtherPortal()
    {
        if (_otherPortal == null) return null;
        
        if (!_otherPortal) 
        {
            _otherPortal = null;
            return null;
        }
        
        if (!_otherPortal.activeInHierarchy)
        {
            return null;
        }
        
        return _otherPortal;
    }

    /// <summary>
    /// Assigns specific materials to the portal frame and initial surface state.
    /// </summary>
    /// <param name="m">The portal material to assign.</param>
    public void AssignColor(Material m)
    {
        var renderer = _frame.GetComponent<Renderer>();
        if (_otherPortal == null)
        {
            _portalMaterial = _surface.GetComponent<Renderer>().material;
            _surface.GetComponent<Renderer>().material = m;
        }
        if (renderer == null)
        {
            Debug.LogWarning("Portal frame has no Renderer!", this);
            return;
        }
        renderer.material = m;
    }

    /// <summary>
    /// Toggles the visibility of all renderers in the frame hierarchy.
    /// </summary>
    /// <param name="active">True to show the frame, false to hide it.</param>
    public void SetFrameActive(bool active)
    {
        if (_frame != null)
        {
            foreach (var r in _frame.GetComponentsInChildren<Renderer>(true))
            {
                r.enabled = active;
            }
        }
    }

    /// <summary>
    /// Retrieves the material currently applied to the portal's rendering surface.
    /// </summary>
    /// <returns>The surface material.</returns>
    public Material GetSurfaceMaterial()
    {
        if (_surface == null)
        {
            Debug.LogWarning("Portal surface is not assigned!", this);
            return null;
        }

        var renderer = _surface.GetComponent<Renderer>();
        if (renderer == null)
        {
            Debug.LogWarning("Portal surface has no Renderer component!", this);
            return null;
        }

        return renderer.material;
    }

    private void Awake()
    {
        _camera = GetComponentInChildren<Camera>();

        if (_camera == null)
        {
            Debug.LogError("PortalController: The 'portalViewCamera' is not assigned!", this);
            this.enabled = false;
            return;
        }

        // Initialize high-resolution render texture for portal view
        renderTexture = new RenderTexture(Screen.width, Screen.height, 24);
        _camera.targetTexture = renderTexture;

        if (_otherPortalMaterial != null)
        {
            _otherPortalMaterial.SetTexture("_MainTex", renderTexture);
            _otherPortalMaterial.SetInt("displayMask", 1);
        }

        TryGetComponent(out _disableWallCollisionTrigger);
    }

    // --- Portal Clipping Globals ---
    private static float _cachedMainNear = -1.0f;
    private static List<PortalLogic> _activePortals = new();
    private static Vector4[] _portalPositions = new Vector4[2];
    private static Vector4[] _portalRight = new Vector4[2];
    private static Vector4[] _portalUp = new Vector4[2];
    private static Vector4[] _portalSizes = new Vector4[2];
    
    // Shader Property IDs
    private static readonly int _ID_PortalCount = Shader.PropertyToID("_PortalCount");
    private static readonly int _ID_PortalPositions = Shader.PropertyToID("_PortalPositions");
    private static readonly int _ID_PortalRight = Shader.PropertyToID("_PortalRight");
    private static readonly int _ID_PortalUp = Shader.PropertyToID("_PortalUp");
    private static readonly int _ID_PortalSizes = Shader.PropertyToID("_PortalSizes");
    
    private void OnEnable()
    {
        PortalCameraRenderer.RegisterPortal(this);
        if (!_activePortals.Contains(this)) _activePortals.Add(this);
    }

    private void OnDisable()
    {
        ResetIgnoredCollisions();
        PortalCameraRenderer.UnregisterPortal(this);
        if (_activePortals.Contains(this)) _activePortals.Remove(this);
    }

    private void OnDestroy()
    {
        ResetIgnoredCollisions();
        
        // Notify players that were using this portal as a destination
        NotifyPlayersUsingThisAsDestination();
        
        // Notify linked portal that this one is being destroyed
        if (_otherPortal != null && _otherPortal)
        {
            PortalLogic otherLogic = _otherPortal.GetComponent<PortalLogic>();
            if (otherLogic != null)
            {
                Debug.Log($"[PORTAL_LOGIC] {name} being destroyed, notifying linked portal to clear reference.");
                otherLogic.ClearOtherPortal();
            }
        }
        
        // Remove from global active list and update shader properties to clear clipping artifacts
        if (_activePortals.Contains(this))
        {
            _activePortals.Remove(this);
        }
        
        UpdateGlobalShaderProperties();
        
        if (_activePortals.Count == 0)
        {
            Shader.SetGlobalInt(_ID_PortalCount, 0);
        }
        
        if (_surface != null) Destroy(_surface);
        if (_frame != null) Destroy(_frame);
    }
    
    /// <summary>
    /// Notifies all teleportable objects interacting with this portal before its destruction 
    /// to avoid race conditions during state reset.
    /// </summary>
    public void NotifyTeleportablesBeforeDestruction()
    {
        try
        {
            TeleportableObject[] allTeleportables = Object.FindObjectsByType<TeleportableObject>(FindObjectsSortMode.None);
            foreach (var to in allTeleportables)
            {
                try
                {
                    if (to == null || !to) continue;
                    
                    ITeleportStrategy strategy = to.GetStrategy();
                    if (strategy == null) continue;

                    if (strategy.IsCurrentToPortal(gameObject) || strategy.IsCurrentFromPortal(gameObject))
                    {
                        Debug.Log($"[PORTAL_LOGIC] Forcing {to.name} exit because portal ({name}) is about to be destroyed.");
                        to.OnPortalExit();
                    }
                }
                catch (System.Exception) { }
            }
        }
        catch (System.Exception) { }
    }
    
    /// <summary>
    /// Fallback notification for player destruction handling.
    /// </summary>
    private void NotifyPlayersUsingThisAsDestination()
    {
        NotifyTeleportablesBeforeDestruction();
    }
    
    private Vector3 _originalLocalPos;
    private Vector3 _originalScale = Vector3.one;
    private bool _initializedState = false;

    private Vector3 _originalFrameLocalPos;
    private Quaternion _originalFrameLocalRot;

    private void Start()
    {
        nearClipLimit = 0.002f;
        _camera = GetComponentInChildren<Camera>();
        screenRenderer = _surface.GetComponent<Renderer>();
        EnablePortal(false);
        
        if (_surface != null)
        {
            _originalLocalPos = _surface.transform.localPosition;
            _originalScale = _surface.transform.localScale;
            
            // Link all manual teleport triggers (sub-components) to this central logic
            var teleports = GetComponentsInChildren<PortalTeleport>(true);
            foreach (var pt in teleports)
            {
                pt.Initialize(this);
            }
            
            // Detach children to avoid non-uniform shear from portable surfaces (e.g. sheared floors)
            _surface.transform.SetParent(null, false); 
            _surface.transform.localScale = _originalScale;
            
            _initializedState = true;
        }

        // Apply clipping exceptions for the frame to prevent it from disappearing
        if (_frame != null)
        {
            var frameRenderer = _frame.GetComponent<Renderer>();
            if (frameRenderer != null)
            {
                 frameRenderer.material.SetFloat("_IgnorePortalClipping", 1.0f);
            }
            
            _originalFrameLocalPos = _frame.transform.localPosition;
            _originalFrameLocalRot = _frame.transform.localRotation;

            _frame.transform.SetParent(null, false);
        }

        // IMMEDIATE SYNC: Ensure detached visual elements match the root transform before physics
        if (_initializedState && _surface != null)
        {
            UpdateSurfaceState();
        }
    }
    
    private void LateUpdate()
    {
        if (_initializedState && _surface != null && Camera.main != null)
        {
            UpdateSurfaceState();
        }

        // Synchronize global shader properties for world clipping logic
        if (_activePortals.Count > 0 && _activePortals[0] == this)
        {
            UpdateGlobalShaderProperties();
        }
    }
    
    /// <summary>
    /// Synchronizes the position and rotation of detached visual elements (surface, frame) 
    /// with the root portal transform.
    /// </summary>
    private void UpdateSurfaceState()
    {
        _surface.transform.rotation = transform.rotation;
        
        Vector3 offset = _originalLocalPos;
        offset.z -= 0.001f; // Epsilon offset to prevent Z-fighting with the wall
        _surface.transform.position = transform.TransformPoint(offset);
        
        _surface.transform.localScale = _originalScale;
        
        if (_frame != null)
        {
            _frame.transform.rotation = transform.rotation * _originalFrameLocalRot;
            _frame.transform.position = transform.TransformPoint(_originalFrameLocalPos);
        }
    }

    /// <summary>
    /// Updates shared shader properties used by world objects for portal clipping.
    /// Also manages the main camera's near clip plane to prevent flickering during crossing.
    /// </summary>
    private static void UpdateGlobalShaderProperties()
    {
        if (Camera.main == null) return;
        
        if (_cachedMainNear < 0) _cachedMainNear = Camera.main.nearClipPlane;

        int count = _activePortals.Count;
        
        // --- Near Clip Plane Management (Anti-Flickering) ---
        float minDistanceToCam = 100.0f;
        Vector3 camPos = Camera.main.transform.position;

        for (int i = 0; i < count; i++)
        {
            if (_activePortals[i] != null && _activePortals[i]._surface != null)
            {
                float d = Vector3.Distance(_activePortals[i]._surface.transform.position, camPos);
                if (d < minDistanceToCam) minDistanceToCam = d;
            }
        }

        // Reduce near clip when very close to a portal to prevent the camera from cutting through walls
        if (minDistanceToCam < 1.0f)
            Camera.main.nearClipPlane = 0.005f; 
        else
            Camera.main.nearClipPlane = _cachedMainNear;

        // --- Shader Coordinate and Dimension Calculation ---
        int shaderCount = Mathf.Min(count, 2); 
        Shader.SetGlobalInt(_ID_PortalCount, shaderCount);
        
        for (int i = 0; i < shaderCount; i++)
        {
            PortalLogic p = _activePortals[i];
            if (p == null || p._surface == null) continue;
            
            Transform surfaceT = p._surface.transform;
            Transform portalRootT = p.transform;
            
            // 1. POSITION: Map to the portal root center on the wall
            _portalPositions[i] = portalRootT.position;
            
            // 2. ORIENTATION: Derive orthogonal basis vectors for the clipping plane
            Vector3 surfForward = surfaceT.forward;
            Vector3 surfRight = surfaceT.right;
            
            // Specialized handling for horizontal portals (floors/ceilings)
            if (Mathf.Abs(Vector3.Dot(surfForward, Vector3.up)) > 0.9f)
            {
                 surfRight.y = 0;
                 surfRight.Normalize();
                 Vector3 surfUp = Vector3.Cross(surfForward.y > 0 ? Vector3.up : Vector3.down, surfRight);
                 _portalRight[i] = surfRight;
                 _portalUp[i] = surfUp;
            }
            else
            {
                // Standard wall portal
                Vector3 surfUp = Vector3.Cross(surfForward, surfRight); 
                _portalRight[i] = surfRight;
                _portalUp[i] = surfUp;
            }
            
            // 3. DIMENSIONS: Use the physical trigger collider bounds to define the clipping aperture
            float radX = 0.5f;
            float radY = 1.0f;

            if (p._disableWallCollisionTrigger != null)
            {
                Vector3 triggerSize = p._disableWallCollisionTrigger.size;
                Vector3 rootScale = portalRootT.lossyScale;

                // Apply a small safety factor (0.99) to prevent ray leaks at the frame edges
                float clipScale = 0.99f; 
                radX = (triggerSize.x * rootScale.x * 0.5f) * clipScale;
                radY = (triggerSize.y * rootScale.y * 0.5f) * clipScale;
            }
            else
            {
                // Fallback dimensions if collider is missing
                radX = 0.75f; 
                radY = 1.35f; 
            }
            
            _portalSizes[i] = new Vector4(radX, radY, 1.0f, 0.0f);
        }
        
        Shader.SetGlobalVectorArray(_ID_PortalPositions, _portalPositions);
        Shader.SetGlobalVectorArray(_ID_PortalRight, _portalRight);
        Shader.SetGlobalVectorArray(_ID_PortalUp, _portalUp);
        Shader.SetGlobalVectorArray(_ID_PortalSizes, _portalSizes);
    }

    /// <summary>
    /// Executes the recursive rendering process for the portal's view.
    /// Captures the scene from the perspective of the linked portal and projects it onto this portal's surface.
    /// </summary>
    public void Render()
    {
        if (_otherPortal == null) return;
        if (!_isActive) return;
        if (_camera == null) return;

        // Ensure the render texture matches the current screen resolution
        if (renderTexture == null || renderTexture.width != Screen.width || renderTexture.height != Screen.height)
        {
            if (renderTexture != null) renderTexture.Release();
            renderTexture = new RenderTexture(Screen.width, Screen.height, 24);
            _camera.targetTexture = renderTexture;
            if (_otherPortalMaterial != null)
            {
                _otherPortalMaterial.SetTexture("_MainTex", renderTexture);
                _otherPortalMaterial.SetInt("displayMask", 1);
            }
        }

        if (!Camera.main) return;
        Transform mainCamTransform = Camera.main.transform;
        
        Matrix4x4 baseProjection = Camera.main.projectionMatrix;
        _camera.projectionMatrix = baseProjection;
        
        // Match the main camera's culling mask but ensure the Player is rendered in the portal view
        _camera.cullingMask = Camera.main.cullingMask;
        int playerLayer = LayerMask.NameToLayer("Player");
        if (playerLayer != -1)
        {
            _camera.cullingMask |= (1 << playerLayer);
        }

        // Specifically hide visual clones from the portal camera to avoid recursion artifacts
        int clonedPlayerLayer = LayerMask.NameToLayer("ClonedPlayer");
        if (clonedPlayerLayer != -1)
        {
            _camera.cullingMask &= ~(1 << clonedPlayerLayer);
        }
        
        Matrix4x4 localToWorldMatrix = mainCamTransform.localToWorldMatrix;
        Vector3[] renderPositions = new Vector3[recursionLimit];
        Quaternion[] renderRotations = new Quaternion[recursionLimit];

        int startIndex = 0;

        // Calculate view matrices for each recursion level
        for (int i = 0; i < recursionLimit; i++)
        {
            // Use stabilized matrices to ensure view consistency and avoid artifacts from parent scaling/shearing
            Matrix4x4 destMatrix = GetStabilizedMatrix();
            
            PortalLogic otherLogicMat = _otherPortal.GetComponent<PortalLogic>();
            Matrix4x4 srcInverseMatrix = (otherLogicMat != null) ? otherLogicMat.GetStabilizedInverseMatrix() : _otherPortal.transform.worldToLocalMatrix;
            
            // Apply the transformation chain: Target -> Half-Turn Flip -> Source Inverse -> Player Current
            localToWorldMatrix = destMatrix * Matrix4x4.Rotate(Quaternion.Euler(0, 180, 0)) * srcInverseMatrix * localToWorldMatrix;
            
            int renderOrderIndex = recursionLimit - i - 1;
            renderPositions[renderOrderIndex] = localToWorldMatrix.GetColumn(3);
            renderRotations[renderOrderIndex] = localToWorldMatrix.rotation;
        }

        // Briefly hide the portal surface so the camera can "see through" it to the geometry behind
        var initialShadowMode = screenRenderer.shadowCastingMode;
        screenRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly;
        
        // Hide the screen on the connected portal to allow depth-peeling/transparency during recursion
        if (_otherPortalMaterial != null) _otherPortalMaterial.SetInt("displayMask", 0);

        // Hide the other portal's frame to prevent back-face geometry from blocking the view
        PortalLogic otherLogic = _otherPortal.GetComponent<PortalLogic>();
        if (otherLogic != null) otherLogic.SetFrameActive(false);

        try
        {
            for (int i = startIndex; i < recursionLimit; i++)
            {
                if (float.IsNaN(renderPositions[i].x) || float.IsInfinity(renderPositions[i].x))
                {
                   continue;
                }
    
                _camera.transform.SetPositionAndRotation(renderPositions[i], renderRotations[i]);
                
                if (_otherPortalMaterial != null && i == startIndex)
                {
                    _otherPortalMaterial.SetInt("displayMask", 1);
                }
    
                SetupObliqueClipPlane(_camera, baseProjection);
                _camera.Render();
            }
        }
        finally
        {
            if (otherLogic != null) otherLogic.SetFrameActive(true);
        }

        screenRenderer.shadowCastingMode = initialShadowMode;
    }

    /// <summary>
    /// Global registry for collision ignore state between object colliders and portal wall colliders.
    /// Key: (objectCollider, wallCollider), Value: number of active portals requiring this collision to be ignored.
    /// </summary>
    private static readonly Dictionary<(Collider, Collider), int> _collisionIgnoreCount = new();

    /// <summary>
    /// Manually registers a clone collider to ensure its collisions are correctly ignored by the portal's wall.
    /// </summary>
    /// <param name="clone">The clone's collider.</param>
    public void RegisterClone(Collider clone)
    {
        OnTriggerEnter(clone);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!_isActive) return;
        if (other == null) return;
        
        TeleportableObject to = other.GetComponent<TeleportableObject>();
        if (to != null)
        {
            if (_objectsInTrigger.Contains(to)) return;

            _objectsInTrigger.Add(to);
            
            GameObject otherPortal = GetOtherPortal();
            if (IsValidGameObject(otherPortal))
            {
                SetWallCollisionIgnored(other, true);
                Debug.Log($"[PORTAL_LOGIC] OnTriggerEnter: Disabled collision for {other.name} on {name}");
            }
        }
        
        if (other.gameObject.name.ToLower() == "player")
        {
            BackPhantom.Init();
        }
    }

    private void OnTriggerStay(Collider other)
    {
        if (!_isActive) return;
        if (other == null) return;

        try
        {
            if (!other || !other.gameObject) return;
            
            // Re-check collision state in case the destination portal was added while the object was already inside
            TeleportableObject to = other.GetComponent<TeleportableObject>();
            if (to != null)
            {
                GameObject otherPortal = GetOtherPortal();
                if (IsValidGameObject(otherPortal))
                {
                    Collider wallCollider = GetWallCollider();
                    if (wallCollider != null)
                    {
                        var key = (other, wallCollider);
                        if (!_collisionIgnoreCount.ContainsKey(key))
                        {
                            SetWallCollisionIgnored(other, true);
                            Debug.Log($"[PORTAL_LOGIC] OnTriggerStay: Late collision disable for {other.name} on {name}");
                        }
                    }
                }
            }
            
            if (other.gameObject.name.ToLower() == "player")
            {
                GameObject otherPortal = GetOtherPortal();
                if (IsValidGameObject(otherPortal))
                {
                    BackPhantom.Sync(gameObject, otherPortal);
                }
            }
        }
        catch (System.Exception)
        {
            // Handle mid-trigger destruction
        }
    }
    
    /// <summary>
    /// Static helper to verify a GameObject is valid and currently active.
    /// </summary>
    private static bool IsValidGameObject(GameObject obj)
    {
        if (obj == null) return false;
        try
        {
            if (!obj) return false;
            return obj.activeInHierarchy;
        }
        catch (System.Exception)
        {
            return false;
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (!_isActive) return;
        if (other == null) return;
        
        TeleportableObject to = null;
        try
        {
            to = other.GetComponent<TeleportableObject>();
            if (to != null)
            {
                _objectsInTrigger.Remove(to);
            }
        }
        catch (System.Exception) { }
        
        try
        {
            if (!other || !other.gameObject) return;
            
            if (to != null)
            {
                // Only restore collision if the object has significantly cleared the wall area 
                // to prevent "sudden force" physics pushes.
                if (_surface != null)
                {
                    Vector3 localPos = _surface.transform.InverseTransformPoint(other.transform.position);
                    float distanceFromWall = Mathf.Abs(localPos.z);
                    
                    if (distanceFromWall > 0.15f)
                    {
                        SetWallCollisionIgnored(other, false);
                        Debug.Log($"[PORTAL_LOGIC] OnTriggerExit: Restored collision for {other.name} on {name} (dist={distanceFromWall:F2})");
                    }
                    else
                    {
                        Debug.Log($"[PORTAL_LOGIC] OnTriggerExit: Skipped restore for {other.name} - too close to wall (dist={distanceFromWall:F2})");
                    }
                }
                else
                {
                    SetWallCollisionIgnored(other, false);
                }
            }
            
            if (other.gameObject.name.ToLower() == "player")
            {
                BackPhantom.Destroy();
            }
        }
        catch (System.Exception)
        {
            // Handle mid-trigger destruction
        }
    }

    /// <summary>
    /// Empty handler for player teleport events.
    /// </summary>
    public void OnPlayerTeleported(GameObject player)
    {
        // Reserved for future specialized camera or logic handling post-teleport
    }
    
    /// <summary>
    /// Explicitly restores wall collision for a collider, bypassing the distance check.
    /// Should be called by Source portals when an object teleports away.
    /// </summary>
    public void RestoreCollisionForObject(Collider col)
    {
        if (col == null) return;
        ForceRestoreCollision(col);
    }
    
    /// <summary>
    /// Updates the reference-counted collision ignore state between an object and the portal's wall.
    /// The actual collision is only re-enabled when the ignore count for the specific collider pair reaches zero.
    /// </summary>
    /// <param name="objCollider">The collider passing through the portal.</param>
    /// <param name="ignore">True to disable collision, false to attempt restoring it.</param>
    public void SetWallCollisionIgnored(Collider objCollider, bool ignore)
    {
        if (objCollider == null) return;
        
        Collider wallCollider = GetWallCollider();
        if (wallCollider == null) return;
        
        var key = (objCollider, wallCollider);
        
        if (ignore)
        {
            if (_collisionIgnoreCount.TryGetValue(key, out int currentCount))
            {
                _collisionIgnoreCount[key] = currentCount + 1;
                Debug.Log($"[PORTAL_LOGIC] SetWallCollisionIgnored: {objCollider.name} vs {wallCollider.name} count++ = {currentCount + 1}");
            }
            else
            {
                _collisionIgnoreCount[key] = 1;
                Physics.IgnoreCollision(objCollider, wallCollider, true);
                Debug.Log($"[PORTAL_LOGIC] SetWallCollisionIgnored: {objCollider.name} vs {wallCollider.name} DISABLED (count=1)");
            }
        }
        else
        {
            if (_collisionIgnoreCount.TryGetValue(key, out int currentCount))
            {
                if (currentCount <= 1)
                {
                    _collisionIgnoreCount.Remove(key);
                    Physics.IgnoreCollision(objCollider, wallCollider, false);
                    Debug.Log($"[PORTAL_LOGIC] SetWallCollisionIgnored: {objCollider.name} vs {wallCollider.name} ENABLED (count=0)");
                }
                else
                {
                    _collisionIgnoreCount[key] = currentCount - 1;
                    Debug.Log($"[PORTAL_LOGIC] SetWallCollisionIgnored: {objCollider.name} vs {wallCollider.name} count-- = {currentCount - 1}");
                }
            }
        }
    }
    
    /// <summary>
    /// Forcibly restores collision for a collider pair, ignoring any existing reference counts.
    /// Used when objects are destroyed or teleported out of the portal's immediate vicinity.
    /// </summary>
    public void ForceRestoreCollision(Collider objCollider)
    {
        if (objCollider == null) return;
        
        Collider wallCollider = GetWallCollider();
        if (wallCollider == null) return;
        
        var key = (objCollider, wallCollider);
        if (_collisionIgnoreCount.ContainsKey(key))
        {
            _collisionIgnoreCount.Remove(key);
            Physics.IgnoreCollision(objCollider, wallCollider, false);
            Debug.Log($"[PORTAL_LOGIC] ForceRestoreCollision: {objCollider.name} vs {wallCollider.name} FORCE ENABLED");
        }
    }
    
    /// <summary>
    /// Retrieves the Collider component of the wall (parent) this portal is attached to.
    /// </summary>
    public Collider GetWallCollider()
    {
        GameObject parentSurface = this.gameObject.transform.parent != null ? this.gameObject.transform.parent.gameObject : null;
        return parentSurface != null ? parentSurface.GetComponent<Collider>() : null;
    }

    /// <summary>
    /// Legacy wrapper for collision management. Deprecated in favor of SetWallCollisionIgnored.
    /// </summary>
    private void IgnoreWallCollision(Collider other, bool enable)
    {
        SetWallCollisionIgnored(other, enable);
    }

    /// <summary>
    /// Resets all collision ignore states specifically associated with this portal's wall.
    /// </summary>
    private void ResetIgnoredCollisions()
    {
        Collider wallCollider = GetWallCollider();
        if (wallCollider == null) return;

        var keysToRemove = new List<(Collider, Collider)>();
        foreach (var kvp in _collisionIgnoreCount)
        {
            if (kvp.Key.Item2 == wallCollider)
            {
                keysToRemove.Add(kvp.Key);
            }
        }

        int restored = 0;
        foreach (var key in keysToRemove)
        {
            _collisionIgnoreCount.Remove(key);
            if (key.Item1 != null)
            {
                Physics.IgnoreCollision(key.Item1, wallCollider, false);
                restored++;
            }
        }

        if (restored > 0)
        {
            Debug.Log($"[PORTAL_LOGIC] ResetIgnoredCollisions restored {restored} collider pair(s) for portal {name}");
        }
    }
    
    /// <summary>
    /// Configures the portal camera's projection matrix to use an oblique clip plane.
    /// This prevents geometry behind the portal from being rendered.
    /// </summary>
    private void SetupObliqueClipPlane(Camera cam, Matrix4x4 baseProjection)
    {
        cam.projectionMatrix = baseProjection;

        Vector3 portalPos = transform.position;
        Vector3 portalNormal = transform.forward;
        
        Vector4 cameraSpaceClipPlane = CameraSpacePlane(cam, portalPos, portalNormal, 1.0f);
        float camSpaceDst = -cameraSpaceClipPlane.w;
        
        if (Mathf.Abs(camSpaceDst) > nearClipLimit)
        {
            cam.projectionMatrix = cam.CalculateObliqueMatrix(cameraSpaceClipPlane);
        }
    }

    /// <summary>
    /// Calculates a clip plane in the camera's local space.
    /// Includes a small depth offset to prevent Z-fighting at the aperture edges.
    /// </summary>
    private static Vector4 CameraSpacePlane(Camera cam, Vector3 pos, Vector3 normal, float sideSign)
    {
        // Maintain a tiny offset (1mm) to prevent Z-fighting while avoiding visible gaps in clones
        Vector3 offsetPos = pos + normal * 0.001f;
        Matrix4x4 m = cam.worldToCameraMatrix;
        Vector3 cpos = m.MultiplyPoint(offsetPos);
        Vector3 cnormal = m.MultiplyVector(normal).normalized * sideSign;
        return new Vector4(cnormal.x, cnormal.y, cnormal.z, -Vector3.Dot(cpos, cnormal));
    }

    /// <summary>
    /// Manually calculates an oblique projection matrix. (Legacy implementation reference)
    /// </summary>
    private static void CalculateObliqueMatrix(ref Matrix4x4 projection, Vector4 clipPlane)
    {
        Vector4 q = projection.inverse * new Vector4(
            Sgn(clipPlane.x),
            Sgn(clipPlane.y),
            1.0f,
            1.0f
        );
        Vector4 c = clipPlane * (2.0f / (Vector4.Dot(clipPlane, q)));

        projection[2]  = c.x - projection[3];
        projection[6]  = c.y - projection[7];
        projection[10] = c.z - projection[11];
        projection[14] = c.w - projection[15];
    }

    private static float Sgn(float a)
    {
        if (a > 0.0f) return 1.0f;
        if (a < 0.0f) return -1.0f;
        return 0.0f;
    }

    /// <summary>
    /// Sets the functional status of the portal and notifies the linked portal to update its visuals.
    /// </summary>
    /// <param name="b">True to enable, false to disable.</param>
    public void EnablePortal(bool b)
    {
        _isActive = b;
        if (_isActive && _otherPortal != null)
        {
            _otherPortal.GetComponent<PortalLogic>().ResetSurfaceMaterial();
        }
    }

    /// <summary>
    /// Checks if the portal is currently functional.
    /// </summary>
    public bool IsPortalActive()
    {
        return _isActive;
    }

    /// <summary>
    /// Returns the dot product between the portal's forward vector and the world Up vector.
    /// Used to determine surface orientation.
    /// </summary>
    public float GetPortalTilt()
    {
        return Vector3.Dot(transform.forward, Vector3.up);
    }

    /// <summary>
    /// Returns a coordinate matrix representing the portal's transform using a shear-stabilized rotation.
    /// </summary>
    public Matrix4x4 GetStabilizedMatrix()
    {
        return Matrix4x4.TRS(transform.position, GetStabilizedRotation(), Vector3.one);
    }

    /// <summary>
    /// Returns the inverse of the shear-stabilized coordinate matrix.
    /// </summary>
    public Matrix4x4 GetStabilizedInverseMatrix()
    {
        return Matrix4x4.TRS(transform.position, GetStabilizedRotation(), Vector3.one).inverse;
    }

    /// <summary>
    /// Calculates a "stabilized" rotation for the portal. 
    /// For horizontal portals (floors/ceilings), it enforces a strictly horizontal Right basis vector 
    /// to fix trapezoidal rendering artifacts and crossing shifts.
    /// </summary>
    public Quaternion GetStabilizedRotation()
    {
        Transform t = transform;
        Vector3 surfForward = t.forward;
        Vector3 surfRight = t.right;
        
        // Flatten the basis for vertical surfaces
        if (Mathf.Abs(Vector3.Dot(surfForward, Vector3.up)) > 0.9f)
        {
             surfRight.y = 0;
             surfRight.Normalize();
             Vector3 surfUp = Vector3.Cross(surfForward, surfRight);
             
             return Quaternion.LookRotation(surfForward, surfUp);
        }
        
        return t.rotation;
    }

    /// <summary>
    /// Transforms a point from world space to the portal's stabilized local coordinate system.
    /// </summary>
    public static Vector3 InverseTransformPointStabilized(PortalLogic portal, Vector3 worldPos)
    {
        Vector3 localPos = worldPos - portal.transform.position;
        return Quaternion.Inverse(portal.GetStabilizedRotation()) * localPos;
    }

    /// <summary>
    /// Transforms a point from the portal's stabilized local space to world space.
    /// </summary>
    public static Vector3 TransformPointStabilized(PortalLogic portal, Vector3 localPos)
    {
        return portal.transform.position + (portal.GetStabilizedRotation() * localPos);
    }

    /// <summary>
    /// Transforms a direction vector to the portal's stabilized local basis.
    /// </summary>
    public static Vector3 InverseTransformDirectionStabilized(PortalLogic portal, Vector3 worldDir)
    {
        return Quaternion.Inverse(portal.GetStabilizedRotation()) * worldDir;
    }

    /// <summary>
    /// Transforms a direction vector from the portal's stabilized local basis to world space.
    /// </summary>
    public static Vector3 TransformDirectionStabilized(PortalLogic portal, Vector3 localDir)
    {
        return portal.GetStabilizedRotation() * localDir;
    }

    /// <summary>
    /// Transforms a point to local space ignoring any shear or hierarchy scaling.
    /// </summary>
    public static Vector3 InverseTransformPointUnscaled(Transform t, Vector3 worldPos)
    {
        Vector3 localPos = worldPos - t.position;
        return Quaternion.Inverse(t.rotation) * localPos;
    }

    /// <summary>
    /// Transforms a point to world space ignoring any shear or hierarchy scaling.
    /// </summary>
    public static Vector3 TransformPointUnscaled(Transform t, Vector3 localPos)
    {
        return t.position + (t.rotation * localPos);
    }

    /// <summary>
    /// Transforms a direction to local space ignoring any shear or hierarchy scaling.
    /// </summary>
    public static Vector3 InverseTransformDirectionUnscaled(Transform t, Vector3 worldDir)
    {
        return Quaternion.Inverse(t.rotation) * worldDir;
    }

    /// <summary>
    /// Transforms a direction to world space ignoring any shear or hierarchy scaling.
    /// </summary>
    public static Vector3 TransformDirectionUnscaled(Transform t, Vector3 localDir)
    {
        return t.rotation * localDir;
    }
}
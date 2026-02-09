using NUnit.Framework;
using UnityEngine;
using UnityEngine.SocialPlatforms;
using UnityEngine.UIElements;
using System.Collections.Generic;

public class PortalLogic : MonoBehaviour
{
    private const float PORTAL_CAMERA_NEAR_CLIP = 0.002f;
    private const float SURFACE_EPSILON_OFFSET = 0.001f;
    private const float NEAR_PORTAL_DISTANCE_THRESHOLD = 1.0f;
    private const float NEAR_PORTAL_CLIP_PLANE = 0.005f;
    private const float VERTICAL_PORTAL_DOT_THRESHOLD = 0.9f;
    private const float CLIP_PLANE_OFFSET = 0.001f;
    private const float PORTAL_SIZE_CLIP_SCALE = 0.99f;
    private const float DEFAULT_PORTAL_RAD_X = 0.5f;
    private const float DEFAULT_PORTAL_RAD_Y = 1.0f;
    private const float FALLBACK_PORTAL_RAD_X = 0.75f;
    private const float FALLBACK_PORTAL_RAD_Y = 1.35f;
    private const float WALL_DISTANCE_RESTORE_THRESHOLD = 0.15f;
    private const float INTERSECTION_VOLUME_THRESHOLD = 0.5f;
    private const float INITIAL_MIN_DISTANCE = 100.0f;
    private const float CACHED_NEAR_UNSET = -1.0f;

    private Camera _camera;
    [SerializeField] private GameObject _frame;
    [SerializeField] private GameObject _surface;

    private bool _isActive;
    private GameObject _otherPortal;
    private Material _portalMaterial;

    // Expose Surface for coordinate calculations (unsheared)
    public Transform Surface => _surface != null ? _surface.transform : transform;

    private Matrix4x4 _originalProjection;
    private Material _otherPortalMaterial;
    private RenderTexture renderTexture;

    public int recursionLimit = 5;
    public float nearClipLimit = 0.2f;
    private Renderer screenRenderer;

    private BoxCollider _disableWallCollisionTrigger;
    private readonly HashSet<Collider> _ignoredColliders = new();
    private readonly HashSet<TeleportableObject> _objectsInTrigger = new();
    /// <summary>
    /// Tracks which colliders had their wall collision disabled by THIS portal's main trigger (PortalLogic).
    /// Used to ensure OnTriggerExit only restores collision for colliders that were actually disabled here.
    /// </summary>
    private readonly HashSet<Collider> _wallCollisionDisabledByThis = new();

    public void ResetSurfaceMaterial()
    {
        _surface.GetComponent<Renderer>().material = _portalMaterial;
    }

    public void SetOtherPortal(GameObject p, Material m)
    {
        // Se stiamo sostituendo il portale collegato, forza l'uscita di tutti gli oggetti nel trigger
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

    public void ClearOtherPortal()
    {
        Debug.Log($"[PORTAL_LOGIC] ClearOtherPortal called on {name}. Forcing exit on {_objectsInTrigger.Count} objects and resetting collisions.");
        _otherPortal = null;
        _otherPortalMaterial = null;
        
        // Forza l'uscita su tutti i TeleportableObjects attualmente nel trigger
        ForceExitAllObjectsInTrigger();
        
        // FIX: Notifica anche tutti i PortalTeleport children per forzare l'uscita
        NotifyPortalTeleportsOfInvalidLink();
        
        ResetIgnoredCollisions();
    }
    
    private void NotifyPortalTeleportsOfInvalidLink()
    {
        try
        {
            // Trova tutti i TeleportableObject nella scena che potrebbero essere nel nostro trigger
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
                            // FIX: Controlla sia origine che destinazione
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
    
    private void ForceExitAllObjectsInTrigger()
    {
        // Crea una copia per evitare modifiche durante l'iterazione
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

    public GameObject GetOtherPortal()
    {
        // Validate the reference is still valid
        if (_otherPortal == null) return null;
        
        // Unity implicit bool check catches destroyed objects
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

    public void SetFrameActive(bool active)
    {
        if (_frame != null)
        {
            // Disable ALL renderers in the frame hierarchy (the frame is a nested prefab with children)
            foreach (var r in _frame.GetComponentsInChildren<Renderer>(true))
            {
                r.enabled = active;
            }
        }
    }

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

    void Awake()
    {

        _camera = GetComponentInChildren<Camera>();

        // Get the material from the Renderer component on this same GameObject.
        // _otherPortalMaterial = GetComponentInChildren<Renderer>().material;

        if (_camera == null)
        {
            Debug.LogError("PortalController: The 'portalViewCamera' is not assigned!", this);
            this.enabled = false;
            return;
        }

        // Create a new RenderTexture with the screen's dimensions.
        // The third argument (24) is the depth buffer bits.
        renderTexture = new RenderTexture(Screen.width, Screen.height, 24);

        // Assign the RenderTexture to the camera that will be rendering the portal's view.
        _camera.targetTexture = renderTexture;

        // Assign the new RenderTexture to the '_MainTex' property of our portal shader.
        if (_otherPortalMaterial != null)
        {
            _otherPortalMaterial.SetTexture("_MainTex", renderTexture);
            _otherPortalMaterial.SetInt("displayMask", 1);
        }

        TryGetComponent(out _disableWallCollisionTrigger);
    }

    // --- Portal Clipping Globals ---
    private static float _cachedMainNear = CACHED_NEAR_UNSET;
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

    void OnEnable()
    {
        PortalCameraRenderer.RegisterPortal(this);
        if (!_activePortals.Contains(this)) _activePortals.Add(this);
    }

    void OnDisable()
    {
        ResetIgnoredCollisions();
        PortalCameraRenderer.UnregisterPortal(this);
        if (_activePortals.Contains(this)) _activePortals.Remove(this);
    }

    void OnDestroy()
    {
        ResetIgnoredCollisions();
        
        // FIX: Notifica i player che stanno usando questo portale come destinazione
        NotifyPlayersUsingThisAsDestination();
        
        // Notifica l'altro portale che questo è stato distrutto
        if (_otherPortal != null && _otherPortal)
        {
            PortalLogic otherLogic = _otherPortal.GetComponent<PortalLogic>();
            if (otherLogic != null)
            {
                Debug.Log($"[PORTAL_LOGIC] {name} being destroyed, notifying linked portal to clear reference.");
                otherLogic.ClearOtherPortal();
            }
        }
        
        // Quando un portale viene distrutto, aggiorna le proprietà shader globali
        // per rimuovere gli artefatti visivi (i "buchi" rimasti)
        if (_activePortals.Contains(this))
        {
            _activePortals.Remove(this);
        }
        
        // Forza l'aggiornamento delle proprietà shader globali
        UpdateGlobalShaderProperties();
        
        // Se non ci sono più portali attivi, resetta tutto a 0
        if (_activePortals.Count == 0)
        {
            Shader.SetGlobalInt(_ID_PortalCount, 0);
        }
        
        // Distruggi gli oggetti del portale
        if (_surface != null) Destroy(_surface);
        if (_frame != null) Destroy(_frame);
    }
    
    /// <summary>
    /// Notifica tutti i player che stanno usando questo portale (come origine o destinazione)
    /// Chiamare PRIMA di Destroy() per evitare race condition con ValidatePortalLinks.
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
    
    private void NotifyPlayersUsingThisAsDestination()
    {
        // Ora gestito da NotifyTeleportablesBeforeDestruction(), ma manteniamo come fallback
        NotifyTeleportablesBeforeDestruction();
    }
    
    // Store original position/scale for dynamic movement logic
    private Vector3 _originalLocalPos;
    private Vector3 _originalScale = Vector3.one;
    private bool _initializedState = false;

    // Frame offset for manual sync
    private Vector3 _originalFrameLocalPos;
    private Quaternion _originalFrameLocalRot;

    void Start()
    {
        nearClipLimit = PORTAL_CAMERA_NEAR_CLIP;
        _camera = GetComponentInChildren<Camera>();
        screenRenderer = _surface.GetComponent<Renderer>();
        //_otherPortal = null;
        EnablePortal(false);
        
        if (_surface != null)
        {
            _originalLocalPos = _surface.transform.localPosition;
            _originalScale = _surface.transform.localScale;
            
            // Inject dependency to ALL PortalTeleport components in the hierarchy (Surface, Frame, etc.)
            // Do this BEFORE detaching anything.
            var teleports = GetComponentsInChildren<PortalTeleport>(true);
            foreach (var pt in teleports)
            {
                pt.Initialize(this);
            }
            
            // Detach surface to prevent inheriting shear from non-uniformly scaled parents (e.g. Floor)
            _surface.transform.SetParent(null, false); 
            _surface.transform.localScale = _originalScale; // Reset to unsheared local scale
            
            _initializedState = true;
        }

        // Protect Frame from Geometric Clipping
        if (_frame != null)
        {
            var frameRenderer = _frame.GetComponent<Renderer>();
            if (frameRenderer != null)
            {
                frameRenderer.material.SetFloat("_IgnorePortalClipping", 1f);
            }
            
            // Capture Frame offsets before detach
            _originalFrameLocalPos = _frame.transform.localPosition;
            _originalFrameLocalRot = _frame.transform.localRotation;

            // Detach Frame as well to prevent Shear
            _frame.transform.SetParent(null, false);
            // Assuming frame scale should be matched or preserved. 
            // Often frames are (1,1,1) locally. 
        }

        // INITIAL SYNC: Ensure Surface and Frame are correctly positioned IMMEDIATELY
        // after being detached, so that the first physics frame (FixedUpdate)
        // has correct transforms for coordinate calculations.
        if (_initializedState && _surface != null)
        {
            UpdateSurfaceState();
        }
    }
    
    // ... existing ...

    void LateUpdate()
    {
        if (_initializedState && _surface != null && Camera.main != null)
        {
            UpdateSurfaceState();
        }

        // Only one portal needs to drive the globals update
        if (_activePortals.Count > 0 && _activePortals[0] == this)
        {
            UpdateGlobalShaderProperties();
        }
    }
    
    private void UpdateSurfaceState()
    {
        // Sync Position and Rotation from Root (this.transform)
        // We use the Root's rotation (Quaternion) which is inherently orthogonal, removing any shear.
        _surface.transform.rotation = transform.rotation;
        
        // Calculate position offset in Root's local space, then transform to World
        // Note: If Root is sheared, TransformPoint uses the sheared matrix. 
        // This puts the point "where it would be if attached", but since we apply orthogonal rotation, 
        // the visual center is correct.
        Vector3 offset = _originalLocalPos;
        offset.z -= SURFACE_EPSILON_OFFSET;
        _surface.transform.position = transform.TransformPoint(offset);
        
        // Slightly larger scale to ensure it covers the hole edges perfectly
        _surface.transform.localScale = _originalScale * 1.000f;
        
        // Sync Frame
        if (_frame != null)
        {
            // Apply root rotation * local rotation
            _frame.transform.rotation = transform.rotation * _originalFrameLocalRot;
            
             // Calculate correct world position for frame
            _frame.transform.position = transform.TransformPoint(_originalFrameLocalPos);
        }
    }

    private static void UpdateGlobalShaderProperties()
    {
        if (Camera.main == null) return;
        
        // Cache default near clip once
        if (_cachedMainNear < 0) _cachedMainNear = Camera.main.nearClipPlane;

        int count = _activePortals.Count;
        
        // --- Gestione Near Clip Plane (Anti-Flickering quando attraversi) ---
        float minDistanceToCam = INITIAL_MIN_DISTANCE;
        Vector3 camPos = Camera.main.transform.position;

        for (int i = 0; i < count; i++)
        {
            if (_activePortals[i] != null && _activePortals[i]._surface != null)
            {
                float d = Vector3.Distance(_activePortals[i]._surface.transform.position, camPos);
                if (d < minDistanceToCam) minDistanceToCam = d;
            }
        }

        // Se sei vicinissimo al portale, riduci il near clip per non vedere il muro tagliato dalla camera stessa
        if (minDistanceToCam < NEAR_PORTAL_DISTANCE_THRESHOLD)
            Camera.main.nearClipPlane = NEAR_PORTAL_CLIP_PLANE; 
        else
            Camera.main.nearClipPlane = _cachedMainNear;

        // --- Calcolo Posizioni e Dimensioni per lo Shader ---
        int shaderCount = Mathf.Min(count, 2); // Supportiamo max 2 portali per il taglio simultaneo
        Shader.SetGlobalInt(_ID_PortalCount, shaderCount);
        
        for (int i = 0; i < shaderCount; i++)
        {
            PortalLogic p = _activePortals[i];
            if (p == null || p._surface == null) continue;
            
            Transform surfaceT = p._surface.transform;
            Transform portalRootT = p.transform;
            
            // 1. POSIZIONE: Usa la radice del portale (che sta sul muro)
            _portalPositions[i] = portalRootT.position;
            
            // 2. ORIENTAMENTO: Calcola i vettori Right/Up forzando l'ortogonalità per evitare distorsioni
            Vector3 surfForward = surfaceT.forward;
            Vector3 surfRight = surfaceT.right;
            
            // Fix per portali a pavimento (Normali verticali)
            if (Mathf.Abs(Vector3.Dot(surfForward, Vector3.up)) > VERTICAL_PORTAL_DOT_THRESHOLD)
            {
                 surfRight.y = 0;
                 surfRight.Normalize();
                 Vector3 surfUp = Vector3.Cross(surfForward.y > 0 ? Vector3.up : Vector3.down, surfRight);
                 _portalRight[i] = surfRight;
                 _portalUp[i] = surfUp;
            }
            else
            {
                // Muro standard
                Vector3 surfUp = Vector3.Cross(surfForward, surfRight); 
                _portalRight[i] = surfRight;
                _portalUp[i] = surfUp;
            }
            
            // 3. DIMENSIONI (Il Fix Importante)
            // Invece di costanti hardcoded, usiamo il trigger collider che definisce il "buco fisico"
            float radX = DEFAULT_PORTAL_RAD_X;
            float radY = DEFAULT_PORTAL_RAD_Y;

            if (p._disableWallCollisionTrigger != null)
            {
                // Prendi la dimensione del box collider (che è locale)
                Vector3 triggerSize = p._disableWallCollisionTrigger.size;
                
                // Prendi la scala globale (lossyScale) per adattarsi a portali scalati
                // Nota: Usiamo lossyScale del ROOT, assumendo che il collider scalato corrisponda al buco visivo
                Vector3 rootScale = portalRootT.lossyScale;

                // Calcola il raggio (metà grandezza)
                // Applichiamo un fattore per essere sicuri di non sbordare oltre la cornice
                radX = (triggerSize.x * rootScale.x * 0.5f) * PORTAL_SIZE_CLIP_SCALE;
                radY = (triggerSize.y * rootScale.y * 0.5f) * PORTAL_SIZE_CLIP_SCALE;
            }
            else
            {
                // Fallback se manca il collider
                radX = FALLBACK_PORTAL_RAD_X; 
                radY = FALLBACK_PORTAL_RAD_Y; 
            }
            
            // Passiamo Z=1.0 e W=0.0 come parametri extra se servissero
            _portalSizes[i] = new Vector4(radX, radY, 1.0f, 0.0f);
        }
        
        // Invia tutto allo shader globale
        Shader.SetGlobalVectorArray(_ID_PortalPositions, _portalPositions);
        Shader.SetGlobalVectorArray(_ID_PortalRight, _portalRight);
        Shader.SetGlobalVectorArray(_ID_PortalUp, _portalUp);
        Shader.SetGlobalVectorArray(_ID_PortalSizes, _portalSizes);
    }

    public void Render()
    {
        if (_otherPortal == null) 
        {
            // Debug.Log($"{name}: Render skipped - No linked portal");
            return;
        }
        if (!_isActive) 
        {
            // Debug.Log($"{name}: Render skipped - Not active");
            return;
        }
        if (_camera == null)
        {
             // Debug.Log($"{name}: Render skipped - No camera");
             return;
        }

        // Ensure texture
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
        
        // Base Setup
        Matrix4x4 baseProjection = Camera.main.projectionMatrix;
        _camera.projectionMatrix = baseProjection;
        
        // Sync culling mask but ensure Player is visible
        _camera.cullingMask = Camera.main.cullingMask;
        int playerLayer = LayerMask.NameToLayer("Player");
        if (playerLayer != -1)
        {
            _camera.cullingMask |= (1 << playerLayer);
        }

        int clonedPlayerLayer = LayerMask.NameToLayer("ClonedPlayer");
        if (clonedPlayerLayer != -1)
        {
            _camera.cullingMask &= ~(1 << clonedPlayerLayer);
        }
        
        Matrix4x4 localToWorldMatrix = mainCamTransform.localToWorldMatrix;
        Vector3[] renderPositions = new Vector3[recursionLimit];
        Quaternion[] renderRotations = new Quaternion[recursionLimit];

        int startIndex = 0;

        // Calculate Recursion Transforms
        for (int i = 0; i < recursionLimit; i++)
        {
            // Calculate matrix: Player -> LinkedPortal (Other) -> This Portal
            // Calculate matrix: Player -> LinkedPortal (Other) -> This Portal
            // Original Update() logic: exit * flip * entry_inv * player
            // Here 'transform' is exit (where we render from), '_otherPortal' is entry (where player is)
            
            // Matrix4x4 flipMatrix = Matrix4x4.Rotate(Quaternion.Euler(0, 180, 0));
            // But doing it every frame/iter is wasteful. 
            // Better to inline or precalc. 
            
            // localToWorldMatrix = transform.localToWorldMatrix * flipMatrix * _otherPortal.transform.worldToLocalMatrix * localToWorldMatrix;
            
            // Wait, standard matrix multiplication order for "Apply A then B" is B * A?
            // Unity Matrix multiplication: A * B means apply B then A? 
            // No, Unity vectors are column vectors. M * v.
            // So Transformations are applied Right to Left.
            // Pos_New = M_Final * Pos.
            // Pos_New = (A * B) * Pos = A * (B * Pos).
            // So "A * B" means "Apply B, then Apply A".
            
            // We want: Player -> WorldToLocal(B) -> Flip -> LocalToWorld(A).
            // So: A * Flip * B_inv * Player.
            
            // FIX: Use Stabilized Matrices to ensure strict view matching with Clone positioning
            // and avoid shear artifacts from parent texturing/scaling.
            Matrix4x4 destMatrix = GetStabilizedMatrix();
            
            PortalLogic otherLogicMat = _otherPortal.GetComponent<PortalLogic>();
            Matrix4x4 srcInverseMatrix = (otherLogicMat != null) ? otherLogicMat.GetStabilizedInverseMatrix() : _otherPortal.transform.worldToLocalMatrix;
            
            localToWorldMatrix = destMatrix * Matrix4x4.Rotate(Quaternion.Euler(0, 180, 0)) * srcInverseMatrix * localToWorldMatrix;
            
            int renderOrderIndex = recursionLimit - i - 1;
            renderPositions[renderOrderIndex] = localToWorldMatrix.GetColumn(3);
            renderRotations[renderOrderIndex] = localToWorldMatrix.rotation;
        }

        // Hide screen so camera can see through
        var initialShadowMode = screenRenderer.shadowCastingMode;
        screenRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly;
        
        // Hide the view on the connected portal (so we can see through it in the render)
        // Wait, if we are rendering View 0 (deepest), we want B's screen to be ON (showing previous frame/nothing?).
        // Reference: linkedPortal.screen.material.SetInt ("displayMask", 0); (BEFORE LOOP)
        // Then inside loop: if (i == startIndex) displayMask = 1.
        // So initially B is OFF (Hole).
        // First pass (Deepest): Turn B ON. (Show "End of Infinity").
        // A renders. A sees B (ON). A captures B's surface.
        // Second pass: B is still ON. A sees B (showing result of First Pass).
        
        if (_otherPortalMaterial != null) _otherPortalMaterial.SetInt("displayMask", 0);

        // Hide the OTHER portal's frame so we don't see the back of it blocking the view
        PortalLogic otherLogic = _otherPortal.GetComponent<PortalLogic>();
        if (otherLogic != null) otherLogic.SetFrameActive(false);

        try
        {
            for (int i = startIndex; i < recursionLimit; i++)
            {
                // Check for safe position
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

        // Restore
        screenRenderer.shadowCastingMode = initialShadowMode;
    }

    /*
    private bool ShouldIgnoreWallCollision(Collider col)
    {
        if (col.gameObject.GetComponent<TeleportableObject>() == null)
        {
            return false;
        }

        Bounds triggerBounds = _disableWallCollisionTrigger.bounds;
        Bounds objBounds = col.bounds;
        
        Vector3 intersectionMin  = Vector3.Max(triggerBounds.min, objBounds.min);
        Vector3 intersectionMax  = Vector3.Min(triggerBounds.max, objBounds.max);
        Vector3 intersectionSize = intersectionMax - intersectionMin;

        if (intersectionSize.x >= 0 && intersectionSize.y >= 0 && intersectionSize.z >= 0)
        {
            float intersectionVolume = intersectionSize.x * intersectionSize.y * intersectionSize.z;
            float objVolume = objBounds.size.x * objBounds.size.y * objBounds.size.z;
            if (intersectionVolume >= (objVolume * 0.5f))
            {
                return true;
            }
        }

        return false;
    }
    */



    // Reference counting for collision ignore state
    // Key: (objectCollider, wallCollider), Value: number of portals currently ignoring this pair
    // Collision is only restored when count reaches 0
    private static readonly Dictionary<(Collider, Collider), int> _collisionIgnoreCount = new();

    /// <summary>
    /// Checks if a world position is within the elliptical portal opening.
    /// Used to prevent wall collision from being disabled at the edges/corners
    /// of the rectangular trigger where the portal surface doesn't actually exist.
    /// This fixes the glitch where approaching the portal edge from outside causes
    /// the player to briefly fall through the wall.
    /// </summary>
    public bool IsInsidePortalOpening(Vector3 worldPos)
    {
        Vector3 localPos = InverseTransformPointStabilized(this, worldPos);

        float radX, radY;

        if (_disableWallCollisionTrigger != null)
        {
            Vector3 triggerSize = _disableWallCollisionTrigger.size;
            Vector3 rootScale = transform.lossyScale;
            radX = triggerSize.x * Mathf.Abs(rootScale.x) * 0.5f;
            radY = triggerSize.y * Mathf.Abs(rootScale.y) * 0.5f;
        }
        else
        {
            radX = DEFAULT_PORTAL_RAD_X;
            radY = DEFAULT_PORTAL_RAD_Y;
        }

        // Ellipse equation: (x/rx)^2 + (y/ry)^2 <= 1
        float nx = localPos.x / radX;
        float ny = localPos.y / radY;
        return (nx * nx + ny * ny) <= 1.0f;
    }

    // Allow external registration of clones (e.g. from PropTeleportStrategy)
    // to ensure they are tracked even if they spawn inside the trigger
    public void RegisterClone(Collider clone)
    {
        OnTriggerEnter(clone);
    }

    void OnTriggerEnter(Collider other)
    {
        if (!_isActive) return;
        if (other == null) return;
        
        // Track TeleportableObjects entering trigger
        TeleportableObject to = other.GetComponent<TeleportableObject>();
        if (to != null)
        {
            // Prevent double-processing if already tracked
            if (_objectsInTrigger.Contains(to)) return;

            _objectsInTrigger.Add(to);
            
            // Only disable collision if there's a valid destination portal
            // AND the object is inside the elliptical portal opening (not at the box corners)
            GameObject otherPortal = GetOtherPortal();
            if (IsValidGameObject(otherPortal))
            {
                if (IsInsidePortalOpening(other.transform.position))
                {
                    SetWallCollisionIgnored(other, true);
                    _wallCollisionDisabledByThis.Add(other);
                    Debug.Log($"[PORTAL_LOGIC] OnTriggerEnter: Disabled collision for {other.name} on {name}");
                }
                else
                {
                    Debug.Log($"[PORTAL_LOGIC] OnTriggerEnter: Skipped collision disable for {other.name} - outside portal opening on {name}");
                }
            }
        }
        
        if (other.gameObject.name.ToLower() == "player")
        {
            BackPhantom.Init();
        }
    }

    void OnTriggerStay(Collider other)
    {
        if (!_isActive) return;
        if (other == null) return;

        try
        {
            if (!other || !other.gameObject) return;
            
            // Check if this is a TeleportableObject that needs collision disabled
            // This handles the case where the destination portal was created AFTER the object entered,
            // or where the object moved from the edge into the portal opening.
            TeleportableObject to = other.GetComponent<TeleportableObject>();
            if (to != null)
            {
                GameObject otherPortal = GetOtherPortal();
                if (IsValidGameObject(otherPortal))
                {
                    bool insideEllipse = IsInsidePortalOpening(other.transform.position);
                    Collider wallCollider = GetWallCollider();
                    if (wallCollider != null)
                    {
                        var key = (other, wallCollider);
                        if (insideEllipse)
                        {
                            // Only disable if not already disabled (count == 0 means not in dict)
                            if (!_collisionIgnoreCount.ContainsKey(key))
                            {
                                SetWallCollisionIgnored(other, true);
                                _wallCollisionDisabledByThis.Add(other);
                                Debug.Log($"[PORTAL_LOGIC] OnTriggerStay: Late collision disable for {other.name} on {name}");
                            }
                        }
                        else if (_wallCollisionDisabledByThis.Contains(other))
                        {
                            // Object moved outside the portal ellipse while still in box trigger
                            // Re-enable collision to prevent falling through wall at edges
                            SetWallCollisionIgnored(other, false);
                            _wallCollisionDisabledByThis.Remove(other);
                            Debug.Log($"[PORTAL_LOGIC] OnTriggerStay: Re-enabled collision for {other.name} - moved outside portal opening on {name}");
                        }
                    }
                }
            }
            
            // Handle BackPhantom sync for player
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
            // Object was destroyed mid-trigger
        }
    }
    
    /// <summary>
    /// Helper statico per verificare se un GameObject è valido e attivo.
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

    void OnTriggerExit(Collider other)
    {
        if (!_isActive) return;
        if (other == null) return;
        
        // Remove from tracking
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
            
            // Restore collision for TeleportableObjects using reference counting
            // Only restore if THIS trigger actually disabled it (tracked by _wallCollisionDisabledByThis)
            if (to != null && _wallCollisionDisabledByThis.Remove(other))
            {
                // Check if the object is far enough from the wall before restoring collision
                // This prevents the "sudden force" when collision is restored too early
                if (_surface != null)
                {
                    Vector3 localPos = _surface.transform.InverseTransformPoint(other.transform.position);
                    float distanceFromWall = Mathf.Abs(localPos.z);
                    
                    // Only restore collision if object is far enough from wall
                    // This prevents physics push when object is still overlapping
                    if (distanceFromWall > WALL_DISTANCE_RESTORE_THRESHOLD)
                    {
                        SetWallCollisionIgnored(other, false);
                        Debug.Log($"[PORTAL_LOGIC] OnTriggerExit: Restored collision for {other.name} on {name} (dist={distanceFromWall:F2})");
                    }
                    else
                    {
                        Debug.Log($"[PORTAL_LOGIC] OnTriggerExit: Skipped restore for {other.name} - too close to wall (dist={distanceFromWall:F2})");
                        // Note: Collision will be restored when the object fully clears the area
                        // or on teleportation via ForceRestoreCollision
                    }
                }
                else
                {
                    // Fallback if no surface - just restore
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
            // Object was destroyed mid-trigger
        }
    }

    public void OnPlayerTeleported(GameObject player)
    {
        Collider playerCollider = player.GetComponent<Collider>();
        if (playerCollider != null)
        {
            // Use ForceRestoreCollision directly or SetWallCollisionIgnored(..., true) depending on what this method did.
            // Wait, OnPlayerTeleported calls IgnoreWallCollision(player, true) which disabled collision.
            // But usually teleporting disables collision on ENTER.
            // Ah, this is called by PlayerTeleportStrategy?
            // If the player JUST teleported, we probably want to disable collision with the NEW wall?
            // Or is this for the OLD wall?
            // Checking usage... assuming it's for the new portal on arrival or old portal on departure?
            // The previous code did IgnoreWallCollision(player, true), so SetWallCollisionIgnored(player, true)
            // SetWallCollisionIgnored(playerCollider, true);
        }
    }
    
    /// <summary>
    /// Restores wall collision for a specific collider. Call this on the SOURCE portal
    /// when an object teleports away, since teleportation bypasses OnTriggerExit.
    /// Uses ForceRestoreCollision to bypass reference counting.
    /// </summary>
    public void RestoreCollisionForObject(Collider col)
    {
        if (col == null) return;
        ForceRestoreCollision(col);
    }
    
    /// <summary>
    /// SINGLE POINT OF TRUTH for portal wall collision management with reference counting.
    /// Use this method instead of calling Physics.IgnoreCollision directly.
    /// Reference counting ensures collisions are only restored when ALL portals have released the object.
    /// </summary>
    /// <param name="objCollider">The collider of the object (player, prop, etc.)</param>
    /// <param name="ignore">True to disable collision (increment count), false to enable collision (decrement count)</param>
    public void SetWallCollisionIgnored(Collider objCollider, bool ignore)
    {
        if (objCollider == null) return;
        
        Collider wallCollider = GetWallCollider();
        if (wallCollider == null) return;
        
        var key = (objCollider, wallCollider);
        
        if (ignore)
        {
            // Increment count
            if (_collisionIgnoreCount.TryGetValue(key, out int currentCount))
            {
                _collisionIgnoreCount[key] = currentCount + 1;
                Debug.Log($"[PORTAL_LOGIC] SetWallCollisionIgnored: {objCollider.name} vs {wallCollider.name} count++ = {currentCount + 1}");
            }
            else
            {
                // First time - actually disable collision
                _collisionIgnoreCount[key] = 1;
                Physics.IgnoreCollision(objCollider, wallCollider, true);
                Debug.Log($"[PORTAL_LOGIC] SetWallCollisionIgnored: {objCollider.name} vs {wallCollider.name} DISABLED (count=1)");
            }
        }
        else
        {
            // Decrement count
            if (_collisionIgnoreCount.TryGetValue(key, out int currentCount))
            {
                if (currentCount <= 1)
                {
                    // Last one - actually enable collision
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
            // If not in dictionary, collision is already enabled - nothing to do
        }
    }
    
    /// <summary>
    /// Force restore collision regardless of count. Use when object is destroyed or teleported.
    /// </summary>
    public void ForceRestoreCollision(Collider objCollider)
    {
        if (objCollider == null) return;
        
        // Clean up ellipse tracking
        _wallCollisionDisabledByThis.Remove(objCollider);
        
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
    /// Gets the wall collider (parent surface) of this portal.
    /// </summary>
    public Collider GetWallCollider()
    {
        GameObject parentSurface = this.gameObject.transform.parent != null ? this.gameObject.transform.parent.gameObject : null;
        return parentSurface != null ? parentSurface.GetComponent<Collider>() : null;
    }

    // DEPRECATED: Use SetWallCollisionIgnored instead
    private void IgnoreWallCollision(Collider other, bool enable)
    {
        SetWallCollisionIgnored(other, enable);
    }

    private void ResetIgnoredCollisions()
    {
        // Clear ellipse tracking
        _wallCollisionDisabledByThis.Clear();
        
        Collider wallCollider = GetWallCollider();
        if (wallCollider == null) return;

        // Find and remove all entries for this wall from the static dictionary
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
    
    void SetupObliqueClipPlane(Camera cam, Matrix4x4 baseProjection)
    {
        cam.projectionMatrix = baseProjection;

        Vector3 portalPos = transform.position;
        Vector3 portalNormal = transform.forward;
        
        // Calculate plane in camera space
        Vector4 cameraSpaceClipPlane = CameraSpacePlane(cam, portalPos, portalNormal, 1.0f);
        
        // Calculate distance for safety check
        // Plane equation: Ax + By + Cz + D = 0.
        // Distance from origin (0,0,0) to plane (nx, ny, nz, d) is D (if normal is normalized).
        // Camera is at origin in Camera Space. 
        // So distance is cameraSpaceClipPlane.w?
        // Let's verify: CameraSpacePlane returns (nx, ny, nz, -dot(cpos, cnormal)).
        // So w is -distance. 
        float camSpaceDst = -cameraSpaceClipPlane.w;
        
        if (Mathf.Abs(camSpaceDst) > nearClipLimit)
        {
            // Use Unity's built-in calculation which handles the projection modification
            cam.projectionMatrix = cam.CalculateObliqueMatrix(cameraSpaceClipPlane);
        }
    }

    static Vector4 CameraSpacePlane(Camera cam, Vector3 pos, Vector3 normal, float sideSign)
    {
        // Offset the clip plane slightly INTO the portal to ensure the frame geometry is fully clipped
        // PREVIOUSLY: 0.02f (2cm) -> Caused a visible gap/seam with clones
        // FIX: Reduced to minimize the gap while still avoiding Z-fighting.
        Vector3 offsetPos = pos + normal * CLIP_PLANE_OFFSET;
        Matrix4x4 m = cam.worldToCameraMatrix;
        Vector3 cpos = m.MultiplyPoint(offsetPos);
        // Vector3 point = m.inverse.MultiplyPoint(new Vector3(0.0f, 0.0f, 0.0f));
        // cpos -= new Vector3(0.0f, point.y, 0.0f);
        Vector3 cnormal = m.MultiplyVector(normal).normalized * sideSign;
        return new Vector4(cnormal.x, cnormal.y, cnormal.z, -Vector3.Dot(cpos, cnormal));
    }

    static void CalculateObliqueMatrix(ref Matrix4x4 projection, Vector4 clipPlane)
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
        if (a > 0.0f)
        {
            return 1.0f;
        }
        if (a < 0.0f)
        {
            return -1.0f;
        }
        
        return 0.0f;
    }

    public void EnablePortal(bool b)
    {
        _isActive = b;
        if (_isActive && _otherPortal != null)
        {
            _otherPortal.GetComponent<PortalLogic>().ResetSurfaceMaterial();
        }
    }

    public bool IsActive()
    {
        return _isActive;
    }

    public float GetPortalTilt()
    {
        return Vector3.Dot(transform.forward, Vector3.up);
    }

    /// <summary>
    /// Returns a matrix that represents the portal's transform using the Stabilized Rotation.
    /// This effectively removes any shear or tilt caused by parent scaling, treating the portal
    /// as a pure window with the enforced orientation.
    /// </summary>
    public Matrix4x4 GetStabilizedMatrix()
    {
        // Use Root Position, Stabilized Rotation, and One Scale
        return Matrix4x4.TRS(transform.position, GetStabilizedRotation(), Vector3.one);
    }

    /// <summary>
    /// Returns the inverse of the Stabilized Matrix.
    /// Used for transforming points into the portal's stabilized local space.
    /// </summary>
    public Matrix4x4 GetStabilizedInverseMatrix()
    {
        return Matrix4x4.TRS(transform.position, GetStabilizedRotation(), Vector3.one).inverse;
    }


    // === Stabilized Helper Methods for Floor Portals ===
    
    /// <summary>
    /// Gets the stabilized rotation of the portal surface.
    /// For wall portals, this is just the transform rotation.
    /// For floor/ceiling portals, this enforces a purely horizontal Right vector
    /// to match the visual clipping and prevent trapezoidal distortion/shifts.
    /// </summary>
    public Quaternion GetStabilizedRotation()
    {
        // FIX: Use the Root transform instead of Surface for orientation basis.
        // Direct root transform is set immediately on instantiation/placement,
        // while Surface.transform might be uninitialized (identity) until the first LateUpdate.
        Transform t = transform;
        
        Vector3 surfForward = t.forward;
        Vector3 surfRight = t.right;
        
        // Check for Floor/Ceiling alignment (Vertical Normal)
        // If so, FLATTEN the basis to avoid trapezoidal intersection with the floor
        // caused by micro-tilts in the X/Z rotation.
        if (Mathf.Abs(Vector3.Dot(surfForward, Vector3.up)) > VERTICAL_PORTAL_DOT_THRESHOLD)
        {
             surfRight.y = 0;
             surfRight.Normalize();
             
             // Re-derive Up from Forward and the now-horizontal Right.
             // Unity is Left-Handed: Cross(Forward, Right) = Up? 
             // Z x X = Y.
             // So Up = Cross(Forward, Right).
             Vector3 surfUp = Vector3.Cross(surfForward, surfRight);
             
             return Quaternion.LookRotation(surfForward, surfUp);
        }
        
        return t.rotation;
    }

    /// <summary>
    /// Transforms a point from world space to local space, using the STABILIZED rotation.
    /// Use this for Teleportation logic to match the visual clipping.
    /// </summary>
    public static Vector3 InverseTransformPointStabilized(PortalLogic portal, Vector3 worldPos)
    {
        // P_local = Rot_inv * (P_world - P_origin)
        Vector3 localPos = worldPos - portal.transform.position;
        return Quaternion.Inverse(portal.GetStabilizedRotation()) * localPos;
    }

    /// <summary>
    /// Transforms a point from local space to world space, using the STABILIZED rotation.
    /// Use this for Teleportation logic to match the visual clipping.
    /// </summary>
    public static Vector3 TransformPointStabilized(PortalLogic portal, Vector3 localPos)
    {
        // P_world = P_origin + (Rot * P_local)
        return portal.transform.position + (portal.GetStabilizedRotation() * localPos);
    }

    /// <summary>
    /// Transforms a direction from world space to local space, using the STABILIZED rotation.
    /// </summary>
    public static Vector3 InverseTransformDirectionStabilized(PortalLogic portal, Vector3 worldDir)
    {
        return Quaternion.Inverse(portal.GetStabilizedRotation()) * worldDir;
    }

    /// <summary>
    /// Transforms a direction from local space to world space, using the STABILIZED rotation.
    /// </summary>
    public static Vector3 TransformDirectionStabilized(PortalLogic portal, Vector3 localDir)
    {
        return portal.GetStabilizedRotation() * localDir;
    }

    // === Static Helpers for Unscaled (Shear-Free) Transformations ===
    // These methods ignore the scale/shear of the hierarchy and strictly use Position and Rotation.
    
    public static Vector3 InverseTransformPointUnscaled(Transform t, Vector3 worldPos)
    {
        // Vector form of Matrix4x4.TRS(t.position, t.rotation, Vector3.one).inverse.MultiplyPoint3x4(worldPos)
        Vector3 localPos = worldPos - t.position;
        return Quaternion.Inverse(t.rotation) * localPos;
    }

    public static Vector3 TransformPointUnscaled(Transform t, Vector3 localPos)
    {
        // Vector form of Matrix4x4.TRS(t.position, t.rotation, Vector3.one).MultiplyPoint3x4(localPos)
        return t.position + (t.rotation * localPos);
    }

    public static Vector3 InverseTransformDirectionUnscaled(Transform t, Vector3 worldDir)
    {
        return Quaternion.Inverse(t.rotation) * worldDir;
    }

    public static Vector3 TransformDirectionUnscaled(Transform t, Vector3 localDir)
    {
        return t.rotation * localDir;
    }
}
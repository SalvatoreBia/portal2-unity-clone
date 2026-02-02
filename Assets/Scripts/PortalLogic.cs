using NUnit.Framework;
using UnityEngine;
using UnityEngine.UIElements;

public class PortalLogic : MonoBehaviour
{
    private Camera _camera;
    [SerializeField] private GameObject _frame;
    [SerializeField] private GameObject _surface;

    private bool _isActive;
    private GameObject _otherPortal;
    private Material _portalMaterial;

    private Matrix4x4 _originalProjection;
    private Material _otherPortalMaterial;
    private RenderTexture renderTexture;

    private float triggerScaleFactorX = 1f;
    private float triggerScaleFactorY = 1.5f;
    private float triggerZExpansion = 0.5f;

    public int recursionLimit = 5;
    public float nearClipLimit = 0.2f;
    private Renderer screenRenderer; 

    public void ResetSurfaceMaterial()
    {
        _surface.GetComponent<Renderer>().material = _portalMaterial;
    }

    public void SetOtherPortal(GameObject p, Material m)
    {
        _otherPortal = p;
        _otherPortalMaterial = m;
        if (renderTexture != null)
        {
            _otherPortalMaterial.SetTexture("_MainTex", renderTexture);
            _otherPortalMaterial.SetInt("displayMask", 1);
        }
    }

    public GameObject GetOtherPortal()
    {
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

    }

    void OnEnable()
    {
        PortalCameraRenderer.RegisterPortal(this);
    }

    void OnDisable()
    {
        PortalCameraRenderer.UnregisterPortal(this);
    }

    void Start()
    {
        _camera = GetComponentInChildren<Camera>();
        screenRenderer = _surface.GetComponent<Renderer>();
        //_otherPortal = null;
        EnablePortal(false);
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
            
            localToWorldMatrix = transform.localToWorldMatrix * Matrix4x4.Rotate(Quaternion.Euler(0, 180, 0)) * _otherPortal.transform.worldToLocalMatrix * localToWorldMatrix;
            
            int renderOrderIndex = recursionLimit - i - 1;
            renderPositions[renderOrderIndex] = localToWorldMatrix.GetColumn(3);
            renderRotations[renderOrderIndex] = localToWorldMatrix.rotation;
            
            // Optimization: Bounds check could go here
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

        // Restore
        screenRenderer.shadowCastingMode = initialShadowMode;
    }

    // Removed Update()
    void OnTriggerEnter(Collider other)
    {
        if (!_isActive) return;
        IgnoreWallCollision(other, true); // TODO: why this here
        if (other.gameObject.name.ToLower() == "player")
        {
            BackPhantom.Init();
        }
    }

    void OnTriggerStay(Collider other)
    {
        if (!_isActive) return;
        IgnoreWallCollision(other, true);
        if (other.gameObject.name.ToLower() == "player")
        {
            BackPhantom.Sync(gameObject, GetOtherPortal());
        }
    }

    void OnTriggerExit(Collider other)
    {
        if (!_isActive) return;
        IgnoreWallCollision(other, false);
        if (other.gameObject.name.ToLower() == "player")
        {
            BackPhantom.Destroy();
        }
    }

    public void OnPlayerTeleported(GameObject player)
    {
        Collider playerCollider = player.GetComponent<Collider>();
        if (playerCollider != null)
        {
            IgnoreWallCollision(playerCollider, true);
        }
    }

    // this method can enable / disable the collider of the 
    // portable surface where the portal is currently placed
    private void IgnoreWallCollision(Collider other, bool enable)
    {
        GameObject parentSurface = this.gameObject.transform.parent.gameObject;
        Collider parentCollider = parentSurface.GetComponent<Collider>();
        if (parentCollider != null)
        {
            Physics.IgnoreCollision(other, parentCollider, enable);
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
        Vector3 offsetPos = pos + normal * 0.0f; // Reduced from 0.01f to prevent slicing artifacts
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

    public void AdjustTriggerSize()
    {
        BoxCollider trigger = GetComponent<BoxCollider>();

        Vector3 newCenter = new Vector3(0f, 0f, trigger.center.z);

        float dot = Vector3.Dot(transform.forward, Vector3.up);

        Vector3 oldSize = trigger.size;
        trigger.size = new Vector3(
            oldSize.x - (triggerScaleFactorX * dot),
            oldSize.y - (triggerScaleFactorY * dot),
            oldSize.z + triggerZExpansion
        );

        trigger.center = newCenter;
    }


}
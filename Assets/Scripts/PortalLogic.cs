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

    void Start()
    {
        _camera = GetComponentInChildren<Camera>();
        //_otherPortal = null;
        EnablePortal(false);
    }

    void Update()
    {
        GameObject player = Managers.Player.GetPlayer();
        if (player == null || _otherPortal == null || !_isActive) return;

        // Get the camera from the other portal.
        Camera otherCamera = _otherPortal.GetComponentInChildren<Camera>();
        if (otherCamera == null) return;

        // Get necessary transforms
        Transform mainCamTransform = Camera.main.transform;
        Transform entryPortalTransform = this.transform;
        Transform exitPortalTransform = _otherPortal.transform;

        // This matrix flips the camera 180 degrees around the portal's local Y (up) axis.
        // This is what makes it look like you're looking "through" to the other side.
        Matrix4x4 flipMatrix = Matrix4x4.Rotate(Quaternion.Euler(0, 180, 0));

        // Calculate the portal camera's world matrix.
        // Reading from right to left:
        // 1. Start with the main camera's world position/rotation.
        // 2. Convert it to be relative to the entry portal (world -> local).
        // 3. Apply the 180-degree flip.
        // 4. Convert that flipped transform to be relative to the exit portal (local -> world).
        Matrix4x4 portalCamMatrix =
            exitPortalTransform.localToWorldMatrix *
            flipMatrix *
            entryPortalTransform.worldToLocalMatrix *
            mainCamTransform.localToWorldMatrix;

        // Apply the calculated matrix to the portal camera.
        otherCamera.transform.SetPositionAndRotation(
            portalCamMatrix.GetColumn(3), // Position is the 4th column (index 3) of the matrix
            portalCamMatrix.rotation      // Rotation can be extracted directly
        );

        // After positioning the camera, set up the clipping plane.
        SetupObliqueClipPlane(otherCamera);
    }
    void OnTriggerEnter(Collider other)
    {
        if (!_isActive) return;
        IgnoreWallCollision(other, true);
    }

    void OnTriggerStay(Collider other)
    {
        if (!_isActive) return;
        IgnoreWallCollision(other, true);
    }

    void OnTriggerExit(Collider other)
    {
        if (!_isActive) return;
        IgnoreWallCollision(other, false);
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
    
    void SetupObliqueClipPlane(Camera cam)
    {
        if (_originalProjection == default(Matrix4x4))
        {
            _originalProjection = cam.projectionMatrix;
        }

        cam.projectionMatrix = _originalProjection;
        Matrix4x4 obliqueProjection = _originalProjection;

        Vector3 portalPos = _otherPortal.transform.position;
        Vector3 portalNormal = _otherPortal.transform.forward;

        Vector4 cameraSpaceClipPlane = CameraSpacePlane(cam, portalPos, portalNormal, 1.0f);
        
        CalculateObliqueMatrix(ref obliqueProjection, cameraSpaceClipPlane);
        
        cam.projectionMatrix = obliqueProjection;
    }

    static Vector4 CameraSpacePlane(Camera cam, Vector3 pos, Vector3 normal, float sideSign)
    {
        Vector3 offsetPos = pos + normal * 0.01f; // Reduced from 0.15f to fix visual artifact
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
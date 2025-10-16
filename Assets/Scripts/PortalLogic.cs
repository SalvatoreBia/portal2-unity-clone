using NUnit.Framework;
using UnityEngine;
using UnityEngine.UIElements;

public class PortalLogic : MonoBehaviour
{
    private Camera _camera;
    private GameObject _player;
    private bool _isActive;
    private GameObject _otherPortal;
    private Matrix4x4 _originalProjection;

    void Start()
    {
        _camera = GetComponentInChildren<Camera>();
        _otherPortal = null;
        EnablePortal(false);
    }

    void Update()
    {
        if (_player == null) return;
        if (!_isActive) return;

        // calculate the angle between the player (in this portal local coordinates)
        // and the forward direction of the this portal
        Vector3 toPlayerLocal = transform.InverseTransformPoint(_player.transform.position);
        toPlayerLocal.y = 0f;
        float horizontalAngle = Vector3.SignedAngle(Vector3.forward, toPlayerLocal, Vector3.up);

        Camera otherCamera = _otherPortal.GetComponentInChildren<Camera>();

        otherCamera.farClipPlane = Mathf.Max(otherCamera.farClipPlane, 1000f);

        otherCamera.transform.localRotation = Quaternion.Euler(0f, horizontalAngle, 0f);

        Vector3 otherCameraLocalMovement = new Vector3(-toPlayerLocal.x, -toPlayerLocal.y, -toPlayerLocal.z);
        Vector3 otherCameraMovement = _otherPortal.transform.TransformPoint(otherCameraLocalMovement);
        otherCamera.transform.position = otherCameraMovement;

        SetupObliqueClipPlane(otherCamera);
    }

    void OnTriggerStay(Collider other)
    {
        if (!_isActive) return;
        EnableWallCollision(other, false);
    }

    void OnTriggerExit(Collider other)
    {
        if (!_isActive) return;
        EnableWallCollision(other, true);
    }

    // this method can enable / disable the collider of the 
    // portable surface where the portal is currently placed
    private void EnableWallCollision(Collider other, bool enable)
    {
        GameObject parentSurface = this.gameObject.transform.parent.gameObject;
        Collider parentCollider = parentSurface.GetComponent<Collider>();
        parentCollider.enabled = enable;
    }

    void TeleportPlayer()
    {
        Vector3 gPortal = transform.TransformDirection(new Vector3(0f, 0f, -1f));
        Vector3 gOther = _otherPortal.transform.TransformDirection(new Vector3(0f, 0f, 1f));
        float angle = Vector3.Angle(gPortal, gOther);
        
        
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
        Vector3 offsetPos = pos + normal * 0.07f;
        Matrix4x4 m = cam.worldToCameraMatrix;
        Vector3 cpos = m.MultiplyPoint(offsetPos);
        Vector3 point = m.inverse.MultiplyPoint(new Vector3(0.0f, 0.0f, 0.0f));
        cpos -= new Vector3(0.0f, point.y, 0.0f);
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
        if (b)
        {
            _otherPortal = GameObject.FindWithTag(
                CompareTag("BluePortalTag") ? "OrangePortalTag" : "BluePortalTag"
            );
        }
    }

    public void SetPlayer(GameObject obj)
    {
        _player = obj;
    }
}
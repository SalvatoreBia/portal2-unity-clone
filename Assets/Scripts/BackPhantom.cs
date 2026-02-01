using UnityEngine;

public class BackPhantom : MonoBehaviour
{
    private static GameObject _phantom;
    private static CapsuleCollider _cc;
    private static Rigidbody _rb;

    private static Transform _holdPoint;
    private static GameObject _heldObject;

    private static GameObject _player;
    private static Camera _playerCamera;
    private static FPSInput _playerInput;

    public static void Init()
    {
        if (_phantom != null) return;
        if (_player == null)
        {
            _player = Managers.Player.GetPlayer();
        }
        if (_playerCamera == null && _player != null)
        {
            _playerCamera = _player.GetComponentInChildren<Camera>();
        }
        if (_playerInput == null && _player != null)
        {
            _playerInput = _player.GetComponent<FPSInput>();
        }

        _phantom = new("Back_Phantom");
        
        _cc = _phantom.AddComponent<CapsuleCollider>();
        _cc.height = 2f;
        _cc.radius = 0.5f;

        _rb = _phantom.AddComponent<Rigidbody>();
        _rb.useGravity = false;
        _rb.isKinematic = true;

        _holdPoint = new GameObject("HoldPoint").transform;
        _holdPoint.SetParent(_phantom.transform, false);

        if (_playerInput != null)
        {
            UpdateHoldPointFromPlayer();
        }
    }

    public static void Destroy()
    {
        _rb = null;
        _cc = null;
        _holdPoint = null;
        _heldObject = null;
        Destroy(_phantom);
        _phantom = null;
    }

    public static void Sync(GameObject src, GameObject dest)
    {
        if (_player == null || _phantom == null) return;

        Vector3 targetPosition = src.transform.InverseTransformPoint(_player.transform.position);
        targetPosition = new Vector3(
            -targetPosition.x, 
            targetPosition.y, 
            -targetPosition.z
        );
        Vector3 finalPos = dest.transform.TransformPoint(targetPosition);

        Transform rotationSource = (_playerCamera != null) ? _playerCamera.transform : _player.transform;
        Quaternion halfTurn = Quaternion.Euler(0, 180, 0);
        Quaternion relativeRot = Quaternion.Inverse(src.transform.rotation) * rotationSource.rotation;
        Quaternion finalRot = dest.transform.rotation * halfTurn * relativeRot;

        _phantom.transform.SetPositionAndRotation(finalPos, finalRot);

        if (_playerInput != null && _holdPoint != null)
        {
            UpdateHoldPointFromPlayer();
        }
    }

    public static Transform GetHoldPoint()
    {
        return _holdPoint;
    }

    public static Transform GetPhantomTransform()
    {
        return _phantom != null ? _phantom.transform : null;
    }

    public static void SetHeldObject(GameObject obj)
    {
        _heldObject = obj;
    }

    public static bool HasHeldObject()
    {
        return _heldObject != null;
    }

    public static void ClearHeldObject()
    {
        _heldObject = null;
    }

    private static void UpdateHoldPointFromPlayer()
    {
        Transform playerHoldArea = _playerInput != null ? _playerInput.GetHoldArea() : null;
        if (playerHoldArea == null || _player == null || _holdPoint == null) return;

        Vector3 localPos = _player.transform.InverseTransformPoint(playerHoldArea.position);
        Quaternion localRot = Quaternion.Inverse(_player.transform.rotation) * playerHoldArea.rotation;

        _holdPoint.localPosition = localPos;
        _holdPoint.localRotation = localRot;
    }
}


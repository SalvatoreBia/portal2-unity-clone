using UnityEngine;

/// <summary>
/// This class is responsible for managing a "phantom" player object.
/// This phantom replicates the player's movement, rotation, and hold point when the player 
/// is near a portal. It is positioned behind the destination portal to allow seamless 
/// teleportation of objects held by the player.
/// For example, if a player enters a portal while holding a cube, the cube might teleport 
/// before the player does. To maintain the "held" state, the cube is transferred to the 
/// phantom's hold point until the player completes the teleportation.
/// </summary>
public class BackPhantom : MonoBehaviour
{
    private const float PHANTOM_CAPSULE_HEIGHT = 2f;
    private const float PHANTOM_CAPSULE_RADIUS = 0.5f;

    /// <summary>
    /// The GameObject representing the phantom player.
    /// </summary>
    private static GameObject _phantom;

    /// <summary>
    /// The CapsuleCollider attached to the phantom to simulate the player's physical presence.
    /// </summary>
    private static CapsuleCollider _cc;

    /// <summary>
    /// The Rigidbody attached to the phantom for physics interactions (set to kinematic).
    /// </summary>
    private static Rigidbody _rb;

    /// <summary>
    /// The transform representing the point where the phantom "holds" objects.
    /// </summary>
    private static Transform _holdPoint;

    /// <summary>
    /// The object currently held by the phantom.
    /// </summary>
    private static GameObject _heldObject;

    /// <summary>
    /// Reference to the actual player GameObject.
    /// </summary>
    private static GameObject _player;

    /// <summary>
    /// Reference to the player's main camera.
    /// </summary>
    private static Camera _playerCamera;

    /// <summary>
    /// Reference to the FPSInput component on the player for input handling and state.
    /// </summary>
    private static FPSInput _playerInput;

    /// <summary>
    /// Initializes the phantom object and its components if it doesn't already exist.
    /// </summary>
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
        _cc.height = PHANTOM_CAPSULE_HEIGHT;
        _cc.radius = PHANTOM_CAPSULE_RADIUS;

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

    /// <summary>
    /// Destroys the phantom object and clears all static references.
    /// </summary>
    public static void Destroy()
    {
        _rb = null;
        _cc = null;
        _holdPoint = null;
        _heldObject = null;
        Destroy(_phantom);
        _phantom = null;
    }

    /// <summary>
    /// Synchronizes the phantom's position and rotation relative to the destination portal
    /// based on the player's position relative to the source portal.
    /// </summary>
    /// <param name="src">The source portal GameObject.</param>
    /// <param name="dest">The destination portal GameObject.</param>
    public static void Sync(GameObject src, GameObject dest)
    {
        if (_player == null || _phantom == null) return;
        if (src == null || dest == null) return;
        if (!src.activeInHierarchy || !dest.activeInHierarchy) return;

        PortalLogic srcLogic = src.GetComponent<PortalLogic>();
        PortalLogic destLogic = dest.GetComponent<PortalLogic>();

        Vector3 targetPosition = PortalLogic.InverseTransformPointStabilized(srcLogic, _player.transform.position);
        targetPosition = new Vector3(
            -targetPosition.x, 
            targetPosition.y, 
            -targetPosition.z
        );

        targetPosition = PortalLogic.TransformPointStabilized(destLogic, targetPosition);
        
        Transform rotationSource = (_playerCamera != null) ? _playerCamera.transform : _player.transform;
        Quaternion halfTurn = Quaternion.Euler(0, 180, 0);
        
        Quaternion srcRot = srcLogic.GetStabilizedRotation();
        Quaternion destRot = destLogic.GetStabilizedRotation();
        
        Quaternion relativeRot = Quaternion.Inverse(srcRot) * rotationSource.rotation;
        Quaternion finalRot = destRot * halfTurn * relativeRot;

        _phantom.transform.SetPositionAndRotation(targetPosition, finalRot);

        if (_playerInput != null && _holdPoint != null)
        {
            UpdateHoldPointFromPlayer();
        }
    }

    /// <summary>
    /// Gets the phantom's hold point transform.
    /// </summary>
    /// <returns>The Transform of the phantom's hold point.</returns>
    public static Transform GetHoldPoint()
    {
        return _holdPoint;
    }

    /// <summary>
    /// Gets the phantom's main transform.
    /// </summary>
    /// <returns>The Transform of the phantom GameObject, or null if it doesn't exist.</returns>
    public static Transform GetPhantomTransform()
    {
        return _phantom != null ? _phantom.transform : null;
    }

    /// <summary>
    /// Sets a reference to the object currently being "held" by the phantom.
    /// </summary>
    /// <param name="obj">The GameObject being held.</param>
    public static void SetHeldObject(GameObject obj)
    {
        _heldObject = obj;
    }

    /// <summary>
    /// Checks if the phantom is currently holding an object.
    /// </summary>
    /// <returns>True if an object is held, false otherwise.</returns>
    public static bool HasHeldObject()
    {
        return _heldObject != null;
    }

    /// <summary>
    /// Resets the phantom's held object reference.
    /// </summary>
    public static void ClearHeldObject()
    {
        _heldObject = null;
    }

    /// <summary>
    /// Updates the phantom's hold point position and rotation to match the player's 
    /// local hold point configuration.
    /// </summary>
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


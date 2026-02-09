using UnityEngine;

/// <summary>
/// classe responsabile della gestione di un giocatore fantasma.
/// <br/><br/>
/// questa copia simula tutto quello che fa il player nel momento in cui
/// quest ultimo entra nel box trigger esterno del portale (quello usato
/// per rilevare oggetti e disattivare le collisioni con il muro dove
/// il portale è piazzato). replica tutti i movimenti, le rotazioni e
/// e l'hold point del player, e verrà generato nell'area DIETRO il portale
/// di uscita.
/// <br/><br/>
/// Questo clone serve per poter implementare il teletrasporto di oggetti
/// tenuti in mano dal player. Esempio : voglio entrare nel portale con
/// un cubo in mano. In poche parole quello che succede è che il cubo entra
/// prima del player, e a un certo punto verrà teletrasportato, quindi il player
/// se lo ritroverà staccato dalle mani. appena viene teletrasportato, passerà
/// nelle mani del phantom, e siccome simula tutti i movimenti del player, è
/// come se lo stesse ancora tenendo in mano. I dettagli implementativi di questa
/// meccanica sono in PropTeleportStrategy.cs
/// </summary>
public class BackPhantom : MonoBehaviour
{
    private const float PHANTOM_CAPSULE_HEIGHT = 2f;
    private const float PHANTOM_CAPSULE_RADIUS = 0.5f;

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
        if (src == null || dest == null) return;
        if (!src.activeInHierarchy || !dest.activeInHierarchy) return;

        // Use Stabilized transformation to avoid shear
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


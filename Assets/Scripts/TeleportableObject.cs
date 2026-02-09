using UnityEngine;
using System.Collections;

public class TeleportableObject : MonoBehaviour
{
    private const float PLAYER_TELEPORT_GRACE_DISTANCE = 0.5f;
    private const float DEFAULT_TELEPORT_GRACE_DISTANCE = 0.2f;

    [Header("Player Settings")]
    public bool isPlayer = false;

    public bool isHeld = false;

    private GameObject _clone;
    public GameObject Clone
    {
        get => _clone;
        set
        {
            if (_clone != null && _clone != value)
            {
                Destroy(_clone);
            }
            _clone = value;
        }
    }
    private float _nextTeleportTime = 0f;
    [SerializeField] private float _teleportCooldown = 0.1f;
    [SerializeField] private float _teleportGraceDistance = 0.2f;

    [Header("Audio")]
    // [SerializeField] private SoundSource _teleportSoundSource; // Moved to PlayerSoundManager

    private ITeleportStrategy _strategy;

    void Awake()
    {
        if (gameObject.CompareTag("Player") || gameObject.name == "Player")
        {
            isPlayer = true;
        }

        if (isPlayer)
        {
            // Player ha bisogno di una grace distance maggiore
            if (_teleportGraceDistance <= DEFAULT_TELEPORT_GRACE_DISTANCE)
            {
                _teleportGraceDistance = PLAYER_TELEPORT_GRACE_DISTANCE;
            }
            _strategy = new PlayerTeleportStrategy(this, _teleportGraceDistance);
        }
        else
        {
            _strategy = new PropTeleportStrategy(this);
        }
    }
    
    public float GetNextTeleportTime()
    {
        return _nextTeleportTime;
    }

    void FixedUpdate()
    {
        _strategy?.FixedUpdate();
    }

    void LateUpdate()
    {
        _strategy?.LateUpdate();
    }

    public void OnPortalEnter(GameObject fromPortal, GameObject toPortal)
    {
        _strategy?.OnPortalEnter(fromPortal, toPortal);
    }

    public void OnPortalStay(GameObject fromPortal, GameObject toPortal)
    {
        _strategy?.OnPortalStay(fromPortal, toPortal);
    }

    public void OnPortalExit()
    {
        _strategy?.OnPortalExit();
    }

    public void SetCooldown()
    {
        _nextTeleportTime = Time.time + _teleportCooldown;
    }

    public ITeleportStrategy GetStrategy()
    {
        return _strategy;
    }

}

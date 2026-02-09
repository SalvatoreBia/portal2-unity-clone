using UnityEngine;

/// <summary>
/// Implements IGameManager to manage player-specific systems, state, and animation proxies.
/// Acts as a central point for accessing the player GameObject and its components.
/// </summary>
public class PlayerManager : MonoBehaviour, IGameManager {
    
    /// <summary> Reference to the root player GameObject. </summary>
    [SerializeField] private GameObject _player;
    
    /// <summary> Reference to the player's input component. </summary>
    private FPSInput fpsInput;
    /// <summary> Reference to the weapon sway and bobbing component. </summary>
    private PortalGunSway portalGunSway;
    /// <summary> Reference to the player's sound effect manager. </summary>
    private PlayerSoundCommunicator soundCommunicator;

    /// <summary> Gets the player's sound communicator. </summary>
    public PlayerSoundCommunicator SoundCommunicator => soundCommunicator;

    /// <summary> Gets the current initialization status of the manager. </summary>
    public ManagerStatus status {get; private set;}
    
    /// <summary>
    /// Detects and initializes references to player components.
    /// Configures weapon effects based on player preferences.
    /// </summary>
    public void Startup()
    {
        status = ManagerStatus.Started;
        
        if (_player == null) _player = GameObject.FindWithTag("Player");
        if (_player != null)
        {
            fpsInput = _player.GetComponent<FPSInput>();
            portalGunSway = _player.GetComponentInChildren<PortalGunSway>();
            soundCommunicator = _player.GetComponent<PlayerSoundCommunicator>();

            if (portalGunSway != null)
            {
                bool effectsActive = PlayerPrefs.GetInt("WeaponEffects", 1) == 1;
                portalGunSway.enableSway = effectsActive;
                portalGunSway.enableBobbing = effectsActive;
                portalGunSway.enableRecoil = effectsActive;
            }
        }
    }

    /// <summary>
    /// Safely retrieves the player GameObject, searching for it if missing.
    /// </summary>
    /// <returns>The player GameObject.</returns>
    public GameObject GetPlayer(){
        if(_player != null)
        {
            return _player;
        } else
        {
            _player = GameObject.FindWithTag("Player");
            if (_player == null) {
                Debug.LogError("Player not found!");
            }
            return _player;
        }
    }

    /// <summary>
    /// Adjusts the weapon's hold state based on whether the player is carrying an object.
    /// </summary>
    /// <param name="isHolding">True if currently holding a physics object.</param>
    public void SetHoldingObject(bool isHolding)
    {
        if (portalGunSway != null)
        {
            portalGunSway.Hold(!isHolding);
        }
    }

    /// <summary>
    /// Checks if the player is currently holding an object.
    /// </summary>
    /// <returns>True if holding an object, false otherwise.</returns>
    public bool IsHoldingObject()
    {
        return fpsInput != null && fpsInput.GetHeldObject() != null;
    }

    /// <summary> Timer for tracking the jump animation duration. </summary>
    private float _jumpAnimTimer;
    /// <summary> Tracks the jumping state from the previous frame. </summary>
    private bool _wasJumping;

    /// <summary>
    /// Detects the start of a jump to trigger visual feedback.
    /// </summary>
    void Update()
    {
        if (fpsInput != null)
        {
            bool isJumping = fpsInput.IsJumping;
            if (isJumping && !_wasJumping)
            {
                _jumpAnimTimer = 0.1f;
            }
            _wasJumping = isJumping;
        }

        if (_jumpAnimTimer > 0)
        {
            _jumpAnimTimer -= Time.deltaTime;
        }
    }

    /// <summary> Gets the current horizontal movement speed of the player's Rigidbody. </summary>
    public float AnimationSpeed
    {
        get
        {
            if (fpsInput == null) return 0f;
            Vector3 vel = fpsInput.GetComponent<Rigidbody>().linearVelocity;
            return new Vector3(vel.x, 0, vel.z).magnitude;
        }
    }

    /// <summary> True if the player has recently started a jump. </summary>
    public bool AnimationIsJumping => _jumpAnimTimer > 0;
    
    /// <summary> True if there is a significant gap below the player's feet. </summary>
    public bool AnimationIsFalling
    {
        get
        {
            if (_player == null) return false;
            return !Physics.Raycast(_player.transform.position, Vector3.down, 2.0f);
        }
    }

    /// <summary> True if the player is moving in their forward hemispherical direction. </summary>
    public bool AnimationWalkForward
    {
        get
        {
            if (fpsInput == null || _player == null) return false;
            
            Vector3 vel = fpsInput.GetComponent<Rigidbody>().linearVelocity;
            Vector3 horizontalVel = new Vector3(vel.x, 0, vel.z);

            if (horizontalVel.sqrMagnitude < 0.01f) return false;

            float dot = Vector3.Dot(horizontalVel.normalized, _player.transform.forward);
            return dot >= -0.01f;
        }
    }

    /// <summary>
    /// Triggers the player's death sequence.
    /// </summary>
    public void Kill()
    {
        if (Managers.GameMenu != null)
        {
            Managers.GameMenu.ShowGameOver();
        }
    }
}
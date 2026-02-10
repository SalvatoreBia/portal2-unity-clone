using UnityEngine;

/// <summary>
/// FPSInput — Player controller (partial class coordinator).
/// 
/// This file contains all fields, serialized properties, constants, and Unity
/// lifecycle methods (Start, Update, LateUpdate, FixedUpdate, OnDisable).
/// 
/// All logic is split into partial-class files under Assets/Scripts/FPSInput/:
///   • FPSInput.Movement.cs      — horizontal movement, sprint, step climbing
///   • FPSInput.Jump.cs           — jump, ground check, coyote time, fall-speed cap, faith plate
///   • FPSInput.Pickup.cs         — object pickup/drop, portal raycast, dragging
///   • FPSInput.PortalHold.cs     — Valve-style portal hold, remote hold, hold transfer
///   • FPSInput.Interaction.cs    — button/radio interaction, tooltip display
///   • FPSInput.Collision.cs      — collision events, emancipation grill, capsule helpers
///   • FPSInput.DeathResume.cs    — death/stop and resume
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public partial class FPSInput : MonoBehaviour
{
    // ===================== CONSTANTS =====================

    private const float DROPPED_OBJECT_IGNORE_TIME = 2.0f;
    private const float VELOCITY_NEAR_ZERO_THRESHOLD = 0.5f;
    private const float INPUT_DEADZONE = 0.01f;
    private const float INPUT_DEADZONE_STEP = 0.1f;
    private const float HOLD_POSITION_THRESHOLD = 0.05f;
    private const float WALL_NORMAL_THRESHOLD = 0.5f;
    private const float FEET_RAYCAST_OFFSET = 0.1f;
    private const float FEET_RAYCAST_DISTANCE = 0.6f;
    private const float STEP_RAYCAST_DISTANCE = 0.8f;
    private const float HOLD_ROTATION_LERP_SPEED = 10f;
    private const float AIR_CONTROL_LERP_SPEED = 10f;
    private const float CAMERA_DEAD_Y = -0.6f;
    private const float CAMERA_ALIVE_Y = 0.6f;
    private const float PUSH_FORCE_MULTIPLIER = 3f;
    private const float FAITHPLATE_LANDING_VELOCITY_THRESHOLD = 0.1f;

    // ===================== SERIALIZED FIELDS =====================

    [Header("Pickup Settings")]
    [SerializeField] Transform holdArea;
    [SerializeField] Camera playerCamera;
    private GameObject heldObj;
    private Rigidbody heldObjRb;

    private Transform _activeHoldArea;
    private Transform _activeRotationSource;
    private bool _portalHoldActive;

    [Header("Physics Parameters")]
    [SerializeField] private float pickupRange = 2.5f;
    [SerializeField] private float pickupForce = 150.0f;
    [SerializeField] private float maxThrowVelocity = 7.0f;

    [Header("Movement Parameters")]
    public float speed = 5.0f;
    [Range(0f, 1f)] public float airControl = 0.7f;

    [Header("Sprint Settings")]
    [Tooltip("Moltiplicatore velocità durante la corsa (es: 2.0 = doppia velocità)")]
    public float sprintSpeedMultiplier = 2.0f;
    [Tooltip("Livelli in cui la corsa è abilitata (1 = Livello_1, 2 = Livello_2, 3 = Livello_3)")]
    public int[] sprintEnabledLevels = new int[] { 1, 2, 3 };
    private bool _isSprinting;

    [Header("Jump Parameters")]
    public float jumpForce = 5.5f;
    [SerializeField] private float groundCheckDistance = 1.1f;
    [Tooltip("Tempo in cui il player può ancora saltare dopo aver lasciato il terreno")]
    [SerializeField] private float coyoteTime = 0.15f;
    [Tooltip("Tempo in cui il salto viene bufferizzato prima di toccare terra")]
    [SerializeField] private float jumpBufferTime = 0.2f;

    [Header("Better Jump")]
    [SerializeField] private float fallMultiplier = 2.5f;

    [Header("Movement Feel")]
    [Tooltip("Velocità di decelerazione a terra (più alto = stop più veloce)")]
    [SerializeField] private float groundDeceleration = 30f;
    [Tooltip("Velocità di accelerazione a terra")]
    [SerializeField] private float groundAcceleration = 20f;

    [SerializeField] private LayerMask draggableMask;
    [Tooltip("Layer per rilevare i portali (assicurati che le superfici dei portali siano su questo layer o Default)")]
    [SerializeField] private LayerMask portalMask = ~0; // Default a Everything

    [Header("Restricted Zones")]
    [SerializeField] private Collider minAreaCollider;
    [SerializeField] private float repulsionForce = 50f;

    [Header("Step Interaction")]
    [SerializeField] private float stepOffset = 0.3f;
    [SerializeField] private float stepClimbSpeed = 2f;

    // ---------- NUOVO: Parametri interazione pulsante ----------
    [Header("Button Interaction")]
    [SerializeField] private float buttonMaxDistance = 2.5f;
    [SerializeField] private LayerMask buttonMask; // opzionale: layer dei soli "Button"
                                                   // Rimosso: _currentButton, _buttonHeld (gestione demandata al bottone stesso)

    private bool _eDownBuffered;
    private bool _eHeldBuffered;
    private bool _eUpBuffered;

    private bool _is_showing_tooltip;

    // ---------- Interni movimento ----------
    private Rigidbody _rb;
    private Collider _playerCollider;
    private float _inputX;
    private float _inputZ;
    private bool _jumpPressed;
    private bool _jumpHeld;
    private bool _isGrounded;
    private bool _dead;

    // Track previous object state for Jump/GroundCheck logic
    private GameObject _lastHeldObj;
    private float _lastDropTime;

    // ---------- NUOVO: Logica Remote Hold (Attraverso portale) ----------
    private GameObject _remoteHoldAnchorObj;
    private Transform _remoteHoldAnchor;
    private Transform _currentSourcePortal; // Il portale vicino al player
    private Transform _currentDestPortal;   // Il portale dove sta l'oggetto

    // ---------- VALVE-STYLE: Portal Hold State Tracking ----------
    // Ispirato al sistema di Portal di Valve (m_bHeldObjectOnOppositeSideOfPortal)
    private bool _heldObjectOnOppositeSide;   // L'oggetto è dall'altra parte del portale?
    private GameObject _heldObjectPortal;      // Il portale che "connette" player e oggetto
    private float _lastGroundedTime;

    private bool _hasJumped; // Tracks if a jump was initiated by input

    // ---------- Coyote Time & Jump Buffer ----------
    private float _lastGroundedMoment;
    private float _lastJumpPressTime;

    // ---------- Portal fall-speed cap (prevents extra downward boost in loops) ----------
    private bool _portalFallSpeedCapActive;
    private float _portalFallSpeedCap;
    private float _portalFallSpeedCapSetTime;
    private const float PORTAL_CAP_MIN_DURATION = 2.0f; // Minimum time before cap can be cleared

    // ---------- FaithPlate Launch State ----------
    private bool _launchedByFaithPlate; // Blocca input WASD quando lanciato dalla FaithPlate

    void Start()
    {
        _rb = GetComponent<Rigidbody>();
        _playerCollider = GetComponent<Collider>();
        _rb.freezeRotation = true;
        _dead = false;

        _activeHoldArea = holdArea;
        _activeRotationSource = transform;
        _portalHoldActive = false;

        // Se non è impostata la camera dall’Inspector, prova a recuperarla
        if (!playerCamera) playerCamera = Camera.main;

        // Creiamo un oggetto vuoto che useremo come ancora per le prese attraverso i portali
        _remoteHoldAnchorObj = new GameObject("RemoteHoldAnchor");
        _remoteHoldAnchor = _remoteHoldAnchorObj.transform;
        _remoteHoldAnchorObj.SetActive(false); // Disattivo di base
        _lastGroundedTime = Time.time;
        _lastGroundedMoment = -10f;
        _lastJumpPressTime = -10f;

        _is_showing_tooltip = false;
    }

    void Update()
    {
        if (_dead)
        {
            if (Input.GetKeyDown(KeyCode.E))
            {
                Resume();
            }
            return;
        }

        // Movimento/jump (input continui)
        HandleMovementInput();
        HandleJumpInput();

        // Bufferizziamo l'input del tasto E qui — non eseguiamo ancora
        // la raycast/interazione: la eseguiamo in LateUpdate, così
        // la camera ha già aggiornato la rotazione (evita miss mentre si
        // muove il mouse nello stesso frame del click).
        _eDownBuffered = Input.GetKeyDown(KeyCode.E);
        _eHeldBuffered = Input.GetKey(KeyCode.E);
        _eUpBuffered = Input.GetKeyUp(KeyCode.E);

        // 0) Check for destroyed held object (e.g. by Emancipation Grill)
        // Check if heldObj is not real null, but Unity null (destroyed)
        if (!System.Object.ReferenceEquals(heldObj, null) && heldObj == null)
        {
            ForceClearHoldState();
        }

        if (Time.timeScale == 0 || _dead) return;

        // NOTE: Interaction logic is handled in LateUpdate to sync with camera

        // Reset events handled in LateUpdate
        // _eDownBuffered = false; // Moved to LateUpdate
        // _eUpBuffered = false;   // Moved to LateUpdate
    }

    void LateUpdate()
    {
        if (_dead) return;

        // 1) Interazione con bottone (prioritaria rispetto al pickup):
        HandleButtonInteraction();

        // 2) Pickup/Drop oggetti (bloccato se sto premendo un bottone):
        HandlePickupInput();

        // Reset degli eventi one-shot (down/up) dopo l'elaborazione
        _eDownBuffered = false;
        _eUpBuffered = false;
        // _eHeldBuffered rimane aggiornato ogni Update
    }

    /// <summary>
    /// Stop sounds when the script is disabled (e.g. death, pause, level switching).
    /// </summary>
    void OnDisable()
    {
        if (Managers.Player != null && Managers.Player.SoundCommunicator != null)
        {
            Managers.Player.SoundCommunicator.StopMovementSounds();
            Managers.Player.SoundCommunicator.StopHoldSound();
        }
    }

    void FixedUpdate()
    {
        if (_dead) return;

        GroundCheck();

        ApplyMovement();
        ApplyJumpForces();

        if (_isGrounded) HandleStepClimb();

        // Walk Sound Logic
        float hSpeed = new Vector3(_rb.linearVelocity.x, 0, _rb.linearVelocity.z).magnitude;

        bool isWalking = _isGrounded && hSpeed > 0.5f;
        // Logic changed: pass absolute speed. 
        // 5.0f is normal speed, 10.0f is sprint.
        Managers.Player.SoundCommunicator?.UpdateWalkSound(isWalking, hSpeed);

        if (heldObj != null) MoveDraggedObject();
        _jumpPressed = false;
    }

    // ===================== ANIMATION PROPERTIES =====================

    public bool IsJumping => _hasJumped;
    public bool IsGrounded => _isGrounded;
}

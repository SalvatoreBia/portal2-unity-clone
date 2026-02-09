using UnityEngine;

/// <summary>
/// Main controller for the player character, handling movement, jumping, inventory/pickup interaction,
/// and portal-specific physics behaviors.
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public class FPSInput : MonoBehaviour
{
    [Header("Pickup Settings")]
    /// <summary> The local transform point where held objects gravitate towards. </summary>
    [SerializeField] Transform holdArea;
    /// <summary> Reference to the player's main viewpoint camera. </summary>
    [SerializeField] Camera playerCamera;
    /// <summary> The GameObject currently being carried by the player. </summary>
    private GameObject heldObj;
    /// <summary> The Rigidbody of the currently held object. </summary>
    private Rigidbody heldObjRb;

    /// <summary> The currently active hold area (may change when holding through portals). </summary>
    private Transform _activeHoldArea;
    /// <summary> The transform used to determine rotation of the held object. </summary>
    private Transform _activeRotationSource;
    /// <summary> True if an object is being held across a portal. </summary>
    private bool _portalHoldActive;

    [Header("Physics Parameters")]
    /// <summary> Maximum distance from which an object can be picked up. </summary>
    [SerializeField] private float pickupRange = 2.5f;
    /// <summary> Force multiplier applied to smooth the held object's movement toward the hold area. </summary>
    [SerializeField] private float pickupForce = 150.0f;
    /// <summary> Maximum velocity allowed when an object is released. </summary>
    [SerializeField] private float maxThrowVelocity = 7.0f;

    [Header("Movement Parameters")]
    /// <summary> Base walking speed. </summary>
    public float speed = 5.0f;
    /// <summary> Multiplier for movement control while in the air (0 to 1). </summary>
    [Range(0f, 1f)] public float airControl = 0.7f;

    [Header("Sprint Settings")]
    /// <summary> Speed multiplier applied when sprinting. </summary>
    [Tooltip("Speed multiplier during sprinting (e.g., 2.0 = double speed).")]
    public float sprintSpeedMultiplier = 2.0f;
    /// <summary> List of level indices where sprinting is permitted. </summary>
    [Tooltip("Levels where sprinting is enabled (1 = Level_1, etc.).")]
    public int[] sprintEnabledLevels = new int[] { 1, 2, 3 };
    /// <summary> Whether the player is currently in a sprinting state. </summary>
    private bool _isSprinting;

    [Header("Jump Parameters")]
    /// <summary> Upward force impulse applied during a jump. </summary>
    public float jumpForce = 5.5f;
    /// <summary> Distance to check below feet for grounding. </summary>
    [SerializeField] private float groundCheckDistance = 1.1f;
    /// <summary> Grace period (seconds) to jump after leaving a platform. </summary>
    [Tooltip("Grace period to jump after leaving a floor surface.")]
    [SerializeField] private float coyoteTime = 0.15f;
    /// <summary> Buffer duration (seconds) to queue a jump before hitting the floor. </summary>
    [Tooltip("Duration to buffer jump input before landing.")]
    [SerializeField] private float jumpBufferTime = 0.2f;

    [Header("Better Jump Physics")]
    /// <summary> Gravity multiplier applied while falling to improve movement feel. </summary>
    [SerializeField] private float fallMultiplier = 2.5f;
    
    [Header("Movement Feel")]
    /// <summary> Rate of horizontal deceleration when no input is provided on the ground. </summary>
    [Tooltip("Rate of deceleration on ground (higher = faster stop).")]
    [SerializeField] private float groundDeceleration = 30f;
    /// <summary> Rate of horizontal acceleration when movement input is provided on the ground. </summary>
    [Tooltip("Rate of acceleration on ground.")]
    [SerializeField] private float groundAcceleration = 20f;

    /// <summary> Layer mask for identifying objects that can be picked up. </summary>
    [SerializeField] private LayerMask draggableMask;
    /// <summary> Layer mask for identifying portals or portal-surface collisions. </summary>
    [Tooltip("Layer for detecting portal triggers.")]
    [SerializeField] private LayerMask portalMask = ~0;

    [Header("Restricted Zones")]
    /// <summary> Collider representing a minimum distance zone to prevent clipping into held objects. </summary>
    [SerializeField] private Collider minAreaCollider;
    /// <summary> Force applied to push objects out of the restricted zone. </summary>
    [SerializeField] private float repulsionForce = 50f;

    [Header("Step Interaction")]
    /// <summary> Maximum height of an obstacle the player can step up onto. </summary>
    [SerializeField] private float stepOffset = 0.3f;
    /// <summary> Speed at which the player climbs up steps. </summary>
    [SerializeField] private float stepClimbSpeed = 2f;

    [Header("Button Interaction")]
    /// <summary> Maximum distance to interact with a pedestal button. </summary>
    [SerializeField] private float buttonMaxDistance = 2.5f;
    /// <summary> Optional filter for button-only collision layers. </summary>
    [SerializeField] private LayerMask buttonMask;
    
    /// <summary> Buffered state for the 'E' key being pressed this frame. </summary>
    private bool _eDownBuffered;
    /// <summary> Buffered state for the 'E' key being held. </summary>
    private bool _eHeldBuffered;
    /// <summary> Buffered state for the 'E' key being released this frame. </summary>
    private bool _eUpBuffered;

    /// <summary> Reference to the player's Rigidbody. </summary>
    private Rigidbody _rb;
    /// <summary> Reference to the player's main Collider. </summary>
    private Collider _playerCollider;
    /// <summary> Current horizontal movement input (X-axis). </summary>
    private float _inputX;
    /// <summary> Current vertical movement input (Z-axis). </summary>
    private float _inputZ;
    /// <summary> True if jump key was pressed this frame. </summary>
    private bool _jumpPressed;
    /// <summary> True if jump key is currently held. </summary>
    private bool _jumpHeld;
    /// <summary> True if the player is considered grounded. </summary>
    private bool _isGrounded;
    /// <summary> True if the player is in a 'death' state. </summary>
    private bool _dead;
    
    /// <summary> Reference to the last object that was dropped, used for ignoring self-collision. </summary>
    private GameObject _lastHeldObj;
    /// <summary> Timestamp of when the last object was dropped. </summary>
    private float _lastDropTime;

    /// <summary> Hidden GameObject used as a coordinate anchor for objects held through portals. </summary>
    private GameObject _remoteHoldAnchorObj;
    /// <summary> Transform of the remote hold anchor. </summary>
    private Transform _remoteHoldAnchor;
    /// <summary> The portal closest to the player during a portal-hold. </summary>
    private Transform _currentSourcePortal;
    /// <summary> The portal where the held object is currently located. </summary>
    private Transform _currentDestPortal;

    /// <summary> Valve-style state: True if the held object is on the opposite side of a portal. </summary>
    private bool _heldObjectOnOppositeSide;
    /// <summary> The portal currently connecting the player to their held object. </summary>
    private GameObject _heldObjectPortal;
    /// <summary> Timestamp of the last frame the player was grounded. </summary>
    private float _lastGroundedTime;

    /// <summary> Internal flag to track if a jump session is active. </summary>
    private bool _hasJumped;
    
    /// <summary> Last recorded moment the player was grounded. </summary>
    private float _lastGroundedMoment;
    /// <summary> Last recorded moment the jump input was pressed. </summary>
    private float _lastJumpPressTime;

    /// <summary> True if a vertical speed cap is active to prevent excessive loop acceleration. </summary>
    private bool _portalFallSpeedCapActive;
    /// <summary> The current vertical speed ceiling. </summary>
    private float _portalFallSpeedCap;
    /// <summary> When the current speed cap was initially set. </summary>
    private float _portalFallSpeedCapSetTime;
    /// <summary> Minimum time a cap must persist to avoid jitter. </summary>
    private const float PORTAL_CAP_MIN_DURATION = 2.0f;

    /// <summary> If true, WASD input is disabled to preserve FaithPlate launch trajectory. </summary>
    private bool _launchedByFaithPlate;

    /// <summary>
    /// Initializes rigidbodies, coordinate anchors, and timers.
    /// </summary>
    void Start()
    {
        _rb = GetComponent<Rigidbody>();
        _playerCollider = GetComponent<Collider>();
        _rb.freezeRotation = true;
        _dead = false;

        _activeHoldArea = holdArea;
        _activeRotationSource = transform;
        _portalHoldActive = false;

        if (!playerCamera) playerCamera = Camera.main;

        _remoteHoldAnchorObj = new GameObject("RemoteHoldAnchor");
        _remoteHoldAnchor = _remoteHoldAnchorObj.transform;
        _remoteHoldAnchorObj.SetActive(false);
        _lastGroundedTime = Time.time;
        _lastGroundedMoment = -10f;
        _lastJumpPressTime = -10f;
    }

    /// <summary>
    /// Handles input gathering and buffering. Coordinates death state resets.
    /// </summary>
    void Update()
    {
        if (_dead)
        {
            if (Input.GetKeyDown(KeyCode.E))
            {
                if (CheckpointSystem.Instance != null)
                {
                    CheckpointSystem.Instance.ResetToLastCheckpoint();
                    Resume();
                }
                else
                {
                    Debug.LogError("CRITICAL ERROR: CheckpointSystem Instance missing from scene!");
                    Resume(); 
                }
            }
            return;
        }

        HandleMovementInput();
        HandleJumpInput();

        _eDownBuffered = Input.GetKeyDown(KeyCode.E);
        _eHeldBuffered = Input.GetKey(KeyCode.E);
        _eUpBuffered = Input.GetKeyUp(KeyCode.E);

        if (!System.Object.ReferenceEquals(heldObj, null) && heldObj == null)
        {
             ForceClearHoldState();
        }

        if (Time.timeScale == 0 || _dead) return;
    }

    /// <summary>
    /// Executes interaction logic after the camera has updated its orientation.
    /// </summary>
    void LateUpdate()
    {
        if (_dead) return;

        HandleButtonInteraction();
        HandlePickupInput();

        _eDownBuffered = false;
        _eUpBuffered = false;
    }

    /// <summary>
    /// Handles physics-based movement, jumping, and object manipulation.
    /// </summary>
    void FixedUpdate()
    {
        if (_dead) return;

        GroundCheck();

        ApplyMovement();
        ApplyJumpForces();

        if (_isGrounded) HandleStepClimb();

        if (heldObj != null) MoveDraggedObject();
        _jumpPressed = false;
    }

    /// <summary>
    /// Gathers raw axes for movement and checks for sprint authorization.
    /// </summary>
    void HandleMovementInput()
    {
        _inputX = Input.GetAxisRaw("Horizontal");
        _inputZ = Input.GetAxisRaw("Vertical");
        
        _isSprinting = Input.GetKey(KeyCode.LeftShift) && IsSprintEnabledInCurrentLevel();
    }

    /// <summary>
    /// Determines if sprinting is allowed based on the current active scene name.
    /// expects scenes to be named "Livello_X".
    /// </summary>
    /// <returns>True if sprinting is permitted.</returns>
    bool IsSprintEnabledInCurrentLevel()
    {
        string sceneName = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
        
        if (sceneName.StartsWith("Livello_"))
        {
            if (int.TryParse(sceneName.Substring(8), out int levelNumber))
            {
                foreach (int enabledLevel in sprintEnabledLevels)
                {
                    if (enabledLevel == levelNumber) return true;
                }
            }
            return false;
        }
        
        return false;
    }

    /// <summary>
    /// Updates jump input buffers and timers.
    /// </summary>
    void HandleJumpInput()
    {
        _jumpHeld = Input.GetButton("Jump");
        if (Input.GetButtonDown("Jump"))
        {
            _jumpPressed = true;
            _lastJumpPressTime = Time.time;
        }
    }

    /// <summary>
    /// Checks for button interaction through raycasting if no object is currently held.
    /// </summary>
    void HandleButtonInteraction()
    {
        if (heldObj != null) return;

        PedestalButton lookedButton = RaycastButton();

        if (_eDownBuffered && lookedButton != null)
        {
            lookedButton.Press();
        }
    }

    /// <summary>
    /// Performs a raycast to detect pedestal buttons within range.
    /// </summary>
    /// <returns>The detected button or null.</returns>
    PedestalButton RaycastButton()
    {
        if (!playerCamera) return null;

        Ray ray = new Ray(playerCamera.transform.position, playerCamera.transform.forward);
        bool hitSomething = (buttonMask.value == 0)
            ? Physics.Raycast(ray, out RaycastHit hit, buttonMaxDistance)
            : Physics.Raycast(ray, out hit, buttonMaxDistance, buttonMask);

        if (!hitSomething) return null;

        var button = hit.collider.GetComponentInParent<PedestalButton>();
        return button;
    }

    /// <summary>
    /// Coordinates picking up or dropping objects based on 'E' input.
    /// Handles portal-aware raycasting.
    /// </summary>
    void HandlePickupInput()
    {
        if (Input.GetKeyDown(KeyCode.E))
        {
            if (heldObj == null)
            {
                if (PortalRaycast(out RaycastHit hit, out bool throughPortal, out Transform hitSourcePortal, out Transform hitDestPortal))
                {
                    CompanionCube cube = hit.transform.GetComponent<CompanionCube>();
                    if (cube != null && !cube.CanPickup) return;

                    PickupObject(hit.transform.gameObject);

                    if (throughPortal)
                    {
                        _heldObjectOnOppositeSide = true;
                        _heldObjectPortal = hitSourcePortal.gameObject;
                        
                        Debug.Log($"[FPSInput] Picked up object through portal. Object on opposite side. Portal: {_heldObjectPortal.name}");
                        
                        _currentSourcePortal = hitSourcePortal;
                        _currentDestPortal = hitDestPortal;
                        _portalHoldActive = true;
                        
                        _activeHoldArea = holdArea;
                        _activeRotationSource = transform;
                    }
                    else
                    {
                        _heldObjectOnOppositeSide = false;
                        _heldObjectPortal = null;
                        _portalHoldActive = false;
                        _activeHoldArea = holdArea;
                        _activeRotationSource = transform;
                        _currentSourcePortal = null;
                        _currentDestPortal = null;
                    }
                }
            }
            else DropObject();
        }
    }

    /// <summary>
    /// Executes a raycast that can recursively traverse active portals.
    /// </summary>
    /// <param name="finalHit">Resulting hit info.</param>
    /// <param name="throughPortal">True if the object was found through a portal.</param>
    /// <param name="srcPortal">The entry portal transform.</param>
    /// <param name="destPortal">The exit portal transform.</param>
    /// <returns>True if a draggable object was hit.</returns>
    private bool PortalRaycast(out RaycastHit finalHit, out bool throughPortal, out Transform srcPortal, out Transform destPortal)
    {
        throughPortal = false;
        srcPortal = null;
        destPortal = null;
        finalHit = new RaycastHit();

        Ray ray = new Ray(playerCamera.transform.position, playerCamera.transform.forward);
        LayerMask combinedMask = draggableMask | portalMask;

        RaycastHit[] hits = Physics.RaycastAll(ray, pickupRange, combinedMask);
        System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

        foreach (RaycastHit hit in hits)
        {
            if (((1 << hit.collider.gameObject.layer) & draggableMask) != 0)
            {
                if (hit.collider.GetComponentInParent<PortalLogic>() == null)
                {
                    if (hit.collider.gameObject.name.EndsWith("_"))
                    {
                        continue;
                    }
                    
                    finalHit = hit;
                    return true;
                }
            }

            PortalLogic portalLogic = hit.collider.GetComponentInParent<PortalLogic>();
            if (portalLogic == null) portalLogic = hit.collider.GetComponentInChildren<PortalLogic>();

            if (portalLogic != null && portalLogic.IsPortalActive())
            {
                GameObject otherPortalObj = portalLogic.GetOtherPortal();
                if (otherPortalObj != null)
                {
                    PortalLogic otherLogic = otherPortalObj.GetComponent<PortalLogic>();
                    if (otherLogic != null && otherLogic.IsPortalActive())
                    {
                        Transform entryT = portalLogic.transform;
                        Transform exitT = otherPortalObj.transform;

                        Vector3 hitPointLocal = entryT.InverseTransformPoint(hit.point);
                        Vector3 exitPointLocal = new Vector3(-hitPointLocal.x, hitPointLocal.y, -hitPointLocal.z);
                        Vector3 rayStartPos = exitT.TransformPoint(exitPointLocal);

                        Vector3 localDir = entryT.InverseTransformDirection(ray.direction);
                        Vector3 localDirExit = new Vector3(-localDir.x, localDir.y, -localDir.z); 
                        Vector3 rayDir = exitT.TransformDirection(localDirExit);

                        float distanceLeft = pickupRange - hit.distance;

                        RaycastHit[] hits2 = Physics.RaycastAll(rayStartPos, rayDir, distanceLeft, draggableMask);
                        System.Array.Sort(hits2, (a, b) => a.distance.CompareTo(b.distance));

                        foreach (RaycastHit hit2 in hits2)
                        {
                            if (hit2.collider.gameObject.name.EndsWith("_"))
                            {
                                continue;
                            }
                            
                            finalHit = hit2;
                            throughPortal = true;
                            srcPortal = entryT;
                            destPortal = exitT;
                            return true;
                        }
                    }
                }
            }
        }

        return false;
    }

    /// <summary>
    /// Gets the currently held object.
    /// </summary>
    public GameObject GetHeldObject()
    {
        return heldObj;
    }

    /// <summary>
    /// Gets the transform where held objects are anchored.
    /// </summary>
    public Transform GetHoldArea()
    {
        return holdArea;
    }

    // ===================== MOVIMENTO/JUMP =====================

    /// <summary>
    /// Checks for valid ground surfaces below the player using multiple raycasts.
    /// Filters out self-collisions, held objects, and portal triggers.
    /// Manages the vertical speed cap for portal oscillations.
    /// </summary>
    void GroundCheck()
    {   
        RaycastHit[] hits = Physics.RaycastAll(transform.position, Vector3.down, groundCheckDistance);
        
        foreach (RaycastHit hit in hits)
        {
            if (hit.collider.gameObject == gameObject) continue;
            if (hit.collider.GetComponentInParent<PortalLogic>() != null) continue;
            if (heldObj != null && hit.collider.gameObject == heldObj) continue;

            if (_lastHeldObj != null && hit.collider.gameObject == _lastHeldObj)
            {
               if (Time.time - _lastDropTime < 2.0f) continue; 
            }

            _isGrounded = true;
            _hasJumped = false;
            _lastGroundedMoment = Time.time;

            bool enoughTimePassed = Time.time - _portalFallSpeedCapSetTime > PORTAL_CAP_MIN_DURATION;
            bool velocityNearZero = Mathf.Abs(_rb.linearVelocity.y) < 0.5f;
            if (enoughTimePassed && velocityNearZero)
            {
                ClearPortalFallSpeedCap();
            }

            if (_launchedByFaithPlate && _rb.linearVelocity.y <= 0.1f)
            {
                _launchedByFaithPlate = false;
            }
            return;
        }
        
        _isGrounded = false;
    }

    /// <summary>
    /// Calculates and applies horizontal movement forces.
    /// Handles air control, sprinting, and repulsion zones for held objects.
    /// </summary>
    void ApplyMovement()
    {
        if (_launchedByFaithPlate)
        {
            return;
        }

        Vector3 input = new Vector3(_inputX, 0f, _inputZ);
        input = Vector3.ClampMagnitude(input, 1f);

        Vector3 restrictionDir = Vector3.zero;
        if (heldObj != null && minAreaCollider != null)
        {
            Collider heldCol = heldObj.GetComponent<Collider>();
            if (heldCol != null && heldCol.bounds.Intersects(minAreaCollider.bounds))
            {
                restrictionDir = heldObj.transform.position - transform.position;
                restrictionDir.y = 0;
                restrictionDir.Normalize();

                if (heldObjRb != null)
                {
                    Vector3 repulsionDir = (heldObj.transform.position - minAreaCollider.bounds.center).normalized;
                    heldObjRb.AddForce(repulsionDir * repulsionForce, ForceMode.Acceleration);
                }
            }
        }

        float currentSpeed = _isSprinting ? speed * sprintSpeedMultiplier : speed;

        if (_isGrounded)
        {
            Vector3 currentHorizontalVel = new Vector3(_rb.linearVelocity.x, 0f, _rb.linearVelocity.z);
            Vector3 targetMove = transform.TransformDirection(input) * currentSpeed;

            if (restrictionDir != Vector3.zero)
            {
                float dot = Vector3.Dot(targetMove, restrictionDir);
                if (dot > 0) targetMove -= restrictionDir * dot;
            }

            Vector3 newHorizontalVel;
            if (input.sqrMagnitude > 0.01f)
            {
                newHorizontalVel = Vector3.MoveTowards(currentHorizontalVel, targetMove, groundAcceleration * Time.fixedDeltaTime);
            }
            else
            {
                newHorizontalVel = Vector3.MoveTowards(currentHorizontalVel, Vector3.zero, groundDeceleration * Time.fixedDeltaTime);
            }

            _rb.linearVelocity = new Vector3(newHorizontalVel.x, _rb.linearVelocity.y, newHorizontalVel.z);
        }
        else
        {
            Vector3 worldMove = transform.TransformDirection(input) * currentSpeed * airControl;

            if (restrictionDir != Vector3.zero)
            {
                float dot = Vector3.Dot(worldMove, restrictionDir);
                if (dot > 0) worldMove -= restrictionDir * dot;
            }
            
            Vector3 currentHorizontalVel = new Vector3(_rb.linearVelocity.x, 0f, _rb.linearVelocity.z);
            
            if (input.sqrMagnitude > 0.01f)
            {
                Vector3 targetVel = Vector3.Lerp(currentHorizontalVel, worldMove, Time.fixedDeltaTime * 10f);
                _rb.linearVelocity = new Vector3(targetVel.x, _rb.linearVelocity.y, targetVel.z);
            }
        }
    }

    /// <summary>
    /// Processes jump requests, implementing coyote time and jump buffering.
    /// Also applies 'Better Jump' gravity scaling for improved fall feel.
    /// </summary>
    void ApplyJumpForces()
    {
        if (_launchedByFaithPlate) return;
        
        float timeSinceGrounded = Time.time - _lastGroundedMoment;
        bool canCoyoteJump = timeSinceGrounded < coyoteTime;
        
        float timeSinceJumpPress = Time.time - _lastJumpPressTime;
        bool hasBufferedJump = timeSinceJumpPress < jumpBufferTime;
        
        bool canJump = _isGrounded || canCoyoteJump;
        
        if ((_jumpPressed || hasBufferedJump) && canJump && !_hasJumped)
        {
            _rb.linearVelocity = new Vector3(_rb.linearVelocity.x, 0f, _rb.linearVelocity.z);
            _rb.AddForce(Vector3.up * jumpForce, ForceMode.Impulse);
            
            _hasJumped = true;
            _lastJumpPressTime = -10f;
            
            Debug.Log($"[Jump] Executed! Coyote: {canCoyoteJump}, Buffered: {hasBufferedJump}");
        }

        if (_rb.linearVelocity.y < 0f)
        {
            if (_portalFallSpeedCapActive)
            {
                float cap = Mathf.Max(0f, _portalFallSpeedCap);
                if (-_rb.linearVelocity.y > cap)
                {
                    _rb.linearVelocity = new Vector3(_rb.linearVelocity.x, -cap, _rb.linearVelocity.z);
                }
                return;
            }

            _rb.linearVelocity += Vector3.up * Physics.gravity.y * (fallMultiplier - 1f) * Time.fixedDeltaTime;
        }
    }

    /// <summary>
    /// Detects low obstacles in the movement direction and automatically bumps the player up (step climbing).
    /// </summary>
    void HandleStepClimb()
    {
        Vector3 input = new Vector3(_inputX, 0f, _inputZ);
        if (input.sqrMagnitude < 0.1f) return;

        Vector3 moveDir = transform.TransformDirection(input).normalized;

        float feetY = _playerCollider.bounds.min.y;
        Vector3 feetPos = new Vector3(transform.position.x, feetY, transform.position.z);

        if (Physics.Raycast(feetPos + Vector3.up * 0.1f, moveDir, out RaycastHit hitLower, 0.6f))
        {
            if (!Physics.Raycast(feetPos + Vector3.up * (stepOffset + 0.1f), moveDir, 0.8f))
            {
                _rb.position += Vector3.up * stepClimbSpeed * Time.fixedDeltaTime;
            }
        }
    }

    // ===================== PICKUP HELPERS =====================

    /// <summary>
    /// Sets up the state for picking up a specific object.
    /// Handles Rigidbody constraints, damping, and collision ignores.
    /// </summary>
    /// <param name="pickObj">The GameObject to grab.</param>
    public void PickupObject(GameObject pickObj)
    {
        heldObjRb = pickObj.GetComponent<Rigidbody>();
        if (heldObjRb != null)
        {
            heldObjRb.useGravity = false;
            heldObjRb.linearDamping = 10f;
            heldObjRb.constraints = RigidbodyConstraints.FreezeRotation;
            heldObj = pickObj;

            Collider objCol = heldObj.GetComponent<Collider>();
            if (_playerCollider != null && objCol != null)
            {
                Physics.IgnoreCollision(_playerCollider, objCol, true);
            }

            TeleportableObject teleportable = heldObj.GetComponent<TeleportableObject>();
            if (teleportable != null)
            {
                teleportable.isHeld = true;
            }

            if (Managers.Player != null && Managers.Player is PlayerManager pm)
            {
                pm.SetHoldingObject(true);
            }

            Managers.Player.SoundCommunicator?.PlayHoldSound();
        }
    }

    /// <summary>
    /// Restores an object to its natural state and releases it from the player's grasp.
    /// Resets all portal-hold state variables.
    /// </summary>
    void DropObject()
    {
        if (heldObjRb != null)
        {
            if (heldObj != null)
            {
                Collider objCol = heldObj.GetComponent<Collider>();
                if (_playerCollider != null && objCol != null)
                {
                    Physics.IgnoreCollision(_playerCollider, objCol, false);
                }

                TeleportableObject teleportable = heldObj.GetComponent<TeleportableObject>();
                if (teleportable != null)
                {
                    teleportable.isHeld = false;
                }
                
                _lastHeldObj = heldObj;
                _lastDropTime = Time.time;
            }

            _heldObjectOnOppositeSide = false;
            _heldObjectPortal = null;
            _portalHoldActive = false;
            _activeHoldArea = holdArea;
            _activeRotationSource = transform;
            _currentSourcePortal = null;
            _currentDestPortal = null;
            _remoteHoldAnchorObj.SetActive(false);

            heldObjRb.useGravity = true;
            heldObjRb.linearDamping = 0.1f;
            heldObjRb.constraints = RigidbodyConstraints.None;
            
            if (heldObjRb.linearVelocity.magnitude > maxThrowVelocity)
            {
                heldObjRb.linearVelocity = heldObjRb.linearVelocity.normalized * maxThrowVelocity;
            }

            heldObjRb.transform.parent = null;
            heldObj = null;
            heldObjRb = null;

            if (Managers.Player != null && Managers.Player is PlayerManager pm)
            {
                pm.SetHoldingObject(false);
            }
            
            Managers.Player.SoundCommunicator?.StopHoldSound();
        }
    }

    /// <summary>
    /// Force drops the currently held object. Called externally when the held object
    /// is teleported separately from the player (e.g., prop crosses portal before player).
    /// </summary>
    public void ForceDropObject()
    {
        DropObject();
    }

    /// <summary>
    /// Enforces a vertical velocity cap, primarily used to prevent infinite gravity acceleration in loops.
    /// </summary>
    /// <param name="speed">The maximum downward speed.</param>
    public void SetPortalFallSpeedCap(float speed)
    {
        _portalFallSpeedCapActive = true;
        _portalFallSpeedCap = Mathf.Max(0f, speed);
        _portalFallSpeedCapSetTime = Time.time;
        Debug.Log("[FPSInput] Portal fall-speed cap set: " + _portalFallSpeedCap);
    }

    /// <summary>
    /// Disables the portal fall-speed cap.
    /// </summary>
    public void ClearPortalFallSpeedCap()
    {
        if (_portalFallSpeedCapActive)
        {
            Debug.Log("[FPSInput] Portal fall-speed cap cleared");
        }
        _portalFallSpeedCapActive = false;
        _portalFallSpeedCap = 0f;
    }

    /// <summary>
    /// Cleans up the hold state without accessing the held object's properties (to avoid null reference if destroyed).
    /// Used for objects destroyed by Emancipation Grills.
    /// </summary>
    public void ForceClearHoldState()
    {
        heldObj = null;
        heldObjRb = null;
        _lastHeldObj = null;

        _heldObjectOnOppositeSide = false;
        _heldObjectPortal = null;
        _portalHoldActive = false;
        _activeHoldArea = holdArea;
        _activeRotationSource = transform;
        _currentSourcePortal = null;
        _currentDestPortal = null;
        if (_remoteHoldAnchorObj != null) _remoteHoldAnchorObj.SetActive(false);

        if (Managers.Player != null && Managers.Player is PlayerManager pm)
        {
            pm.SetHoldingObject(false);
        }

        Managers.Player.SoundCommunicator?.StopHoldSound();
    }

    /// <summary>
    /// Smoothly moves and rotates the currently held object toward the target hold area.
    /// Handles specialized 'Valve-style' cross-portal holding, calculating mirrored transformations
    /// so the object tracks the player through the portal aperture.
    /// </summary>
    void MoveDraggedObject()
    {
        if (_activeHoldArea == null) return;

        if (_heldObjectOnOppositeSide && _heldObjectPortal != null)
        {
            PortalLogic portalLogic = _heldObjectPortal.GetComponent<PortalLogic>();
            if (portalLogic != null && portalLogic.IsPortalActive())
            {
                GameObject otherPortal = portalLogic.GetOtherPortal();
                if (otherPortal != null)
                {
                    Transform srcPortal = _heldObjectPortal.transform;
                    Transform dstPortal = otherPortal.transform;
                    
                    Vector3 localHoldPos = srcPortal.InverseTransformPoint(holdArea.position);
                    Vector3 mirroredPos = new Vector3(-localHoldPos.x, localHoldPos.y, -localHoldPos.z);
                    Vector3 targetPos = dstPortal.TransformPoint(mirroredPos);
                    
                    Quaternion srcRot = Quaternion.LookRotation(-srcPortal.forward, srcPortal.up);
                    Quaternion dstRot = Quaternion.LookRotation(dstPortal.forward, dstPortal.up);
                    Quaternion rotDelta = dstRot * Quaternion.Inverse(srcRot);
                    Quaternion targetRot = rotDelta * holdArea.rotation;
                    
                    if (Vector3.Distance(heldObj.transform.position, targetPos) > 0.05f)
                    {
                        Vector3 toTarget = (targetPos - heldObj.transform.position);
                        heldObjRb.AddForce(toTarget * pickupForce, ForceMode.Acceleration);
                    }
                    
                    heldObjRb.MoveRotation(Quaternion.Lerp(heldObj.transform.rotation, targetRot, Time.fixedDeltaTime * 10f));
                    return;
                }
            }
            
            Debug.Log("[FPSInput] Portal no longer valid while holding object on opposite side. Dropping.");
            DropObject();
            return;
        }

        if (_portalHoldActive && _remoteHoldAnchorObj.activeSelf && _currentSourcePortal != null && _currentDestPortal != null)
        {
            Vector3 localHoldPos = _currentSourcePortal.InverseTransformPoint(holdArea.position);
            Vector3 mirroredPos = new Vector3(-localHoldPos.x, localHoldPos.y, -localHoldPos.z);
            _remoteHoldAnchor.position = _currentDestPortal.TransformPoint(mirroredPos);
            
            Quaternion srcRot = Quaternion.LookRotation(-_currentSourcePortal.forward, _currentSourcePortal.up);
            Quaternion dstRot = Quaternion.LookRotation(_currentDestPortal.forward, _currentDestPortal.up);
            Quaternion rotDelta = dstRot * Quaternion.Inverse(srcRot);
            _remoteHoldAnchor.rotation = rotDelta * holdArea.rotation;
        }

        if (Vector3.Distance(heldObj.transform.position, _activeHoldArea.position) > 0.05f)
        {
            Vector3 toTarget = (_activeHoldArea.position - heldObj.transform.position);
            heldObjRb.AddForce(toTarget * pickupForce, ForceMode.Acceleration);
        }

        Transform rotSource = (_activeRotationSource != null) ? _activeRotationSource : transform;
        Quaternion finalTargetRot = rotSource.rotation;
        heldObjRb.MoveRotation(Quaternion.Lerp(heldObj.transform.rotation, finalTargetRot, Time.fixedDeltaTime * 10f));
    }

    /// <summary>
    /// Initiates a hold state from a portal transition. Used when an object is teleported
    /// but must maintain its relative attachment to the player across the portal aperture.
    /// </summary>
    /// <param name="newHeldObj">The new instance of the held object (after cloning/teleporting).</param>
    /// <param name="portalHoldArea">The remote transform to follow.</param>
    /// <param name="portalRotationSource">The remote rotation source to follow.</param>
    public void BeginPortalHold(GameObject newHeldObj, Transform portalHoldArea, Transform portalRotationSource)
    {
        if (newHeldObj == null) return;

        heldObj = newHeldObj;
        heldObjRb = newHeldObj.GetComponent<Rigidbody>();

        if (heldObjRb != null)
        {
            heldObjRb.useGravity = false;
            heldObjRb.linearDamping = 10f;
            heldObjRb.constraints = RigidbodyConstraints.FreezeRotation;
        }

        Collider objCol = newHeldObj.GetComponent<Collider>();
        if (_playerCollider != null && objCol != null)
        {
            Physics.IgnoreCollision(_playerCollider, objCol, true);
        }

        TeleportableObject teleportable = newHeldObj.GetComponent<TeleportableObject>();
        if (teleportable != null)
        {
            teleportable.isHeld = true;
        }

        _activeHoldArea = portalHoldArea != null ? portalHoldArea : holdArea;
        _activeRotationSource = portalRotationSource != null ? portalRotationSource : transform;
        _portalHoldActive = true;

        if (Managers.Player != null && Managers.Player is PlayerManager pm)
        {
            pm.SetHoldingObject(true);
        }
    }

    /// <summary>
    /// Resets the hold area to the standard local settings, typically called when
    /// the player crosses the portal or the object returns to the same side.
    /// </summary>
    public void EndPortalHold()
    {
        if (!_portalHoldActive) return;

        _activeHoldArea = holdArea;
        _activeRotationSource = transform;
        _portalHoldActive = false;
        
        _remoteHoldAnchorObj.SetActive(false);
        _currentSourcePortal = null;
        _currentDestPortal = null;
    }

    /// <summary>
    /// Checks if the player is currently exerting a "remote hold" through a portal via an anchor object.
    /// </summary>
    /// <returns>True if remote hold is currently active.</returns>
    public bool IsRemoteHoldActive()
    {
        return _portalHoldActive && _remoteHoldAnchorObj != null && _remoteHoldAnchorObj.activeSelf;
    }

    /// <summary>
    /// Safely transfers a remote hold state to a local one when the object completes its transition.
    /// Typically called when an object held through a portal finally emerges on the player's side.
    /// </summary>
    /// <param name="newObj">The local instance of the object to hold.</param>
    public void TransferRemoteHoldToLocal(GameObject newObj)
    {
        if (!_portalHoldActive) return;

        heldObj = newObj;
        heldObjRb = newObj.GetComponent<Rigidbody>();

        if (heldObjRb != null)
        {
            heldObjRb.useGravity = false;
            heldObjRb.linearDamping = 10f;
            heldObjRb.constraints = RigidbodyConstraints.FreezeRotation;
        }

        Collider objCol = newObj.GetComponent<Collider>();
        if (_playerCollider != null && objCol != null)
        {
            Physics.IgnoreCollision(_playerCollider, objCol, true);
        }

        TeleportableObject teleportable = newObj.GetComponent<TeleportableObject>();
        if (teleportable != null)
        {
            teleportable.isHeld = true;
        }

        _activeHoldArea = holdArea;
        _activeRotationSource = transform;
        _portalHoldActive = false;
        
        _remoteHoldAnchorObj.SetActive(false);
        _currentSourcePortal = null;
        _currentDestPortal = null;
        
        _heldObjectOnOppositeSide = false;
        _heldObjectPortal = null;
    }

    // ===================== VALVE-STYLE PORTAL HOLD API =====================
    // These functions implement Valve's Portal system for tracking objects
    // that cross portals while being held.

    /// <summary>
    /// Toggles the 'opposite side' state when a held object crosses a portal.
    /// This follows Valve's Portal logic for tracking objects held through apertures.
    /// </summary>
    /// <param name="portal">The portal being crossed.</param>
    public void ToggleHeldObjectOnOppositeSide(GameObject portal)
    {
        _heldObjectOnOppositeSide = !_heldObjectOnOppositeSide;
        
        if (_heldObjectOnOppositeSide)
        {
            _heldObjectPortal = portal;
            Debug.Log($"[FPSInput] Held object now on OPPOSITE side. Portal: {portal?.name}");
        }
        else
        {
            _heldObjectPortal = null;
            Debug.Log("[FPSInput] Held object now on SAME side as player.");
        }
    }

    /// <summary>
    /// Updates the hold state when the player themselves crosses a portal while carrying an object.
    /// </summary>
    /// <param name="exitPortal">The portal the player just emerged from.</param>
    public void OnPlayerTeleportedWithHeldObject(GameObject exitPortal)
    {
        if (heldObj == null) return;

        _heldObjectOnOppositeSide = !_heldObjectOnOppositeSide;

        if (_heldObjectOnOppositeSide)
        {
            _heldObjectPortal = exitPortal;
            Debug.Log($"[FPSInput] Player teleported. Held object stayed behind. Portal: {exitPortal?.name}");
        }
        else
        {
            _heldObjectPortal = null;
            Debug.Log("[FPSInput] Player teleported. Held object back on same side.");
            
            SnapHeldObjectToHoldArea();
        }
    }

    /// <summary>
    /// Returns true if the held object is currently on the opposite side of a portal.
    /// </summary>
    public bool IsHeldObjectOnOppositeSide()
    {
        return _heldObjectOnOppositeSide && heldObj != null;
    }

    /// <summary>
    /// Returns the portal that is currently 'connecting' the player to their held object.
    /// </summary>
    public GameObject GetHeldObjectPortal()
    {
        return _heldObjectPortal;
    }

    /// <summary>
    /// Instantly snaps the held object to the local hold area's position and rotation.
    /// </summary>
    private void SnapHeldObjectToHoldArea()
    {
        if (heldObj == null || heldObjRb == null) return;
        
        heldObjRb.MovePosition(holdArea.position);
        heldObjRb.MoveRotation(holdArea.rotation);
    }

    /// <summary>
    /// Transfers the player's grasp to a new GameObject instance.
    /// Used when objects are cloned during portal transitions.
    /// </summary>
    /// <param name="newObj">The new object to hold.</param>
    public void TransferHoldToNewObject(GameObject newObj)
    {
        if (newObj == null) return;

        if (heldObj != null)
        {
            Collider oldCol = heldObj.GetComponent<Collider>();
            if (_playerCollider != null && oldCol != null)
            {
                Physics.IgnoreCollision(_playerCollider, oldCol, false);
            }
        }

        heldObj = newObj;
        heldObjRb = newObj.GetComponent<Rigidbody>();

        if (heldObjRb != null)
        {
            heldObjRb.useGravity = false;
            heldObjRb.linearDamping = 10f;
            heldObjRb.constraints = RigidbodyConstraints.FreezeRotation;
        }

        Collider objCol = newObj.GetComponent<Collider>();
        if (_playerCollider != null && objCol != null)
        {
            Physics.IgnoreCollision(_playerCollider, objCol, true);
        }

        TeleportableObject teleportable = newObj.GetComponent<TeleportableObject>();
        if (teleportable != null)
        {
            teleportable.isHeld = true;
        }
        
        Debug.Log($"[FPSInput] Hold transferred to new object: {newObj.name}");
    }

    /// <summary>
    /// Fully resets all portal-related hold state variables.
    /// </summary>
    public void ResetPortalHoldState()
    {
        _heldObjectOnOppositeSide = false;
        _heldObjectPortal = null;
        _portalHoldActive = false;
        _activeHoldArea = holdArea;
        _activeRotationSource = transform;
        
        if (_remoteHoldAnchorObj != null)
        {
            _remoteHoldAnchorObj.SetActive(false);
        }
        _currentSourcePortal = null;
        _currentDestPortal = null;
    }

    // ===================== DEAD/RESUME =====================

    /// <summary>
    /// Disables player input and lowers the camera. Typically called on death.
    /// </summary>
    public void Stop()
    {
        Debug.LogError($"[FPS_INPUT_STOP] Player Stop() called! This disables player input.");
        DropObject();
        _dead = true;

        Vector3 newLocalCamPos = new Vector3(
            playerCamera.transform.localPosition.x,
            -0.6f,
            playerCamera.transform.localPosition.z
        );

        playerCamera.transform.localPosition = newLocalCamPos;

        MouseLook[] mls = GetComponentsInChildren<MouseLook>();
        foreach (MouseLook comp in mls) comp.Stop();
    }

    /// <summary>
    /// Re-enables player input and resets camera height.
    /// </summary>
    void Resume()
    {
        Vector3 newLocalCamPos = new Vector3(
            playerCamera.transform.localPosition.x,
            0.6f,
            playerCamera.transform.localPosition.z
        );

        playerCamera.transform.localPosition = newLocalCamPos;
        _dead = false;

        MouseLook[] mls = GetComponentsInChildren<MouseLook>();
        foreach (MouseLook comp in mls) comp.Resume();
    }

    // ===================== ANIMATION PROPERTIES =====================
    public bool IsJumping => _hasJumped;
    public bool IsGrounded => _isGrounded;

    // ===================== FAITHPLATE LAUNCH CONTROL =====================
    /// <summary>
    /// Locks or unlocks WASD input. Used by FaithPlates to preserve launch trajectories.
    /// </summary>
    /// <param name="launched">True to block input.</param>
    public void SetLaunchedByFaithPlate(bool launched)
    {
        _launchedByFaithPlate = launched;
    }

    /// <summary>
    /// Unlocks input if the player hits a wall after a FaithPlate launch.
    /// </summary>
    void OnCollisionEnter(Collision collision)
    {
        if (_launchedByFaithPlate)
        {
            foreach (ContactPoint contact in collision.contacts)
            {
                if (Mathf.Abs(contact.normal.y) < 0.5f)
                {
                    _launchedByFaithPlate = false;
                    return;
                }
            }
        }
    }

    /// <summary>
    /// Handles wall-touch unlocking for FaithPlate launches and physical pushing of draggable objects.
    /// </summary>
    void OnCollisionStay(Collision collision)
    {
        if (_launchedByFaithPlate)
        {
            foreach (ContactPoint contact in collision.contacts)
            {
                if (Mathf.Abs(contact.normal.y) < 0.5f)
                {
                    _launchedByFaithPlate = false;
                    break;
                }
            }
        }

        if (heldObj == null && (_inputX != 0 || _inputZ != 0))
        {
            GameObject otherObj = collision.gameObject;
            if (((1 << otherObj.layer) & draggableMask) != 0)
            {
                Rigidbody objRb = otherObj.GetComponent<Rigidbody>();
                if (objRb != null && !objRb.isKinematic)
                {
                    Vector3 pushDir = new Vector3(_inputX, 0f, _inputZ);
                    pushDir = transform.TransformDirection(pushDir);
                    pushDir.y = 0;
                    pushDir.Normalize();

                    float pushForce = speed * 3f;
                    objRb.AddForce(pushDir * pushForce, ForceMode.Force);
                }
            }
        }
    }

    /// <summary>
    /// Checks if the player is currently inside an Emancipation Grill surface.
    /// </summary>
    /// <returns>True if overlapping a grill.</returns>
    public bool IsOnEmancipationGrill()
    {
        CapsuleCollider cc = (CapsuleCollider)_playerCollider;
        GetCapsulePoints(cc, out Vector3 point1, out Vector3 point2);
        
        return Physics.CheckCapsule(point1, point2, cc.radius, LayerMask.GetMask("EmancipationGrill"), QueryTriggerInteraction.Collide);
    }

    /// <summary>
    /// Calculates the two sphere centers of a capsule collider for use in capsule overlap checks.
    /// </summary>
    void GetCapsulePoints(CapsuleCollider cc, out Vector3 p1, out Vector3 p2)
    {
        float halfHeight = (cc.height /2f) - cc.radius;
        Vector3 direction = Vector3.up * halfHeight;

        p1 = cc.transform.position + cc.center + direction;
        p2 = cc.transform.position + cc.center - direction;
    }
}
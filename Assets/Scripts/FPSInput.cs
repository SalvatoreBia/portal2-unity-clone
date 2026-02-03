using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class FPSInput : MonoBehaviour
{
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

    [Header("Jump Parameters")]
    public float jumpForce = 4.0f;
    [SerializeField] private float groundCheckDistance = 1.1f;

    [Header("Better Jump")]
    [SerializeField] private float fallMultiplier = 2.5f;

    [SerializeField] private LayerMask draggableMask;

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
    private ButtonTrigger _currentButton;          // bottone attualmente sotto al mirino
    private bool _buttonHeld;                      // stiamo tenendo premuto il bottone?
    
    private bool _eDownBuffered;
    private bool _eHeldBuffered;
    private bool _eUpBuffered;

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
    private float _lastGroundedTime;

    private bool _hasJumped; // Tracks if a jump was initiated by input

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
        _lastGroundedTime = Time.time;
    }

    void Update()
    {
        if (_dead)
        {
            if (Input.GetKeyDown(KeyCode.E))
            {
                // FIX: Controllo di sicurezza prima di chiamare il Singleton
                if (CheckpointSystem.Instance != null)
                {
                    CheckpointSystem.Instance.ResetToLastCheckpoint();
                    Resume();
                }
                else
                {
                    Debug.LogError("ERRORE CRITICO: Manca l'oggetto 'CheckpointSystem' nella scena! Aggiungilo alla Hierarchy.");
                    Resume(); 
                }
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
    }

    void LateUpdate()
    {
        if (_dead) return;

        // 1) Interazione con bottone (prioritaria rispetto al pickup):
        HandleButtonInteraction();

        // 2) Pickup/Drop oggetti (bloccato se sto premendo un bottone):
        if (!_buttonHeld) HandlePickupInput();

        // Reset degli eventi one-shot (down/up) dopo l'elaborazione
        _eDownBuffered = false;
        _eUpBuffered = false;
        // _eHeldBuffered rimane aggiornato ogni Update
    }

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

    // ===================== INPUT/STATE =====================

    void HandleMovementInput()
    {
        _inputX = Input.GetAxisRaw("Horizontal");
        _inputZ = Input.GetAxisRaw("Vertical");
    }

    void HandleJumpInput()
    {
        _jumpHeld = Input.GetButton("Jump");
        if (Input.GetButtonDown("Jump"))
            _jumpPressed = true;
    }

    // ===================== INTERAZIONE BOTTONE =====================

    void HandleButtonInteraction()
    {
        // Se sto trasportando un oggetto, NON posso premere il bottone
        if (heldObj != null)
        {
            // se per qualche motivo avevamo un bottone attivo, rilascialo
            if (_buttonHeld && _currentButton != null)
                ReleaseButton();
            return;
        }

        // Determina se stiamo guardando un ButtonTrigger entro distanza massima
        ButtonTrigger lookedButton = RaycastButton();

        // Aggiorna riferimento corrente SOLO se non stiamo già tenendo premuto
        // un bottone: in tal caso dobbiamo mantenere il riferimento al bottone
        // originariamente premuto così da poter chiamare StopPress su quello.
        if (!_buttonHeld)
            _currentButton = lookedButton;

        // Usa i buffer dell'input (set in Update, processati qui in LateUpdate)
        // PRESS
        if (_eDownBuffered && lookedButton != null)
        {
            lookedButton.Press();
            _buttonHeld = true;
        }

        // RELEASE tramite rilascio del tasto
        if (_buttonHeld && _eUpBuffered)
        {
            ReleaseButton();
            return;
        }

        // HOLD: se sto tenendo E, ma NON sto più guardando il bottone attivo -> rilascio
        if (_buttonHeld && _eHeldBuffered)
        {
            if (lookedButton == null)
                ReleaseButton();
        }
    }

    ButtonTrigger RaycastButton()
    {
        if (!playerCamera) return null;

        Ray ray = new Ray(playerCamera.transform.position, playerCamera.transform.forward);
        bool hitSomething = (buttonMask.value == 0)
            ? Physics.Raycast(ray, out RaycastHit hit, buttonMaxDistance)                          // nessun mask: colpisci tutto
            : Physics.Raycast(ray, out hit, buttonMaxDistance, buttonMask);                       // con mask: solo layer selezionati

        if (!hitSomething) return null;

        // Cerchiamo un ButtonTrigger esattamente sull’oggetto colpito
        var trigger = hit.collider.GetComponent<ButtonTrigger>();
        return trigger;
    }

    void ReleaseButton()
    {
        if (_currentButton != null)
            _currentButton.StopPress();

        _buttonHeld = false;
    }

    // ===================== PICKUP OGGETTI =====================

    void HandlePickupInput()
    {
        if (_portalHoldActive) return;
        // Premi una volta E: pickup o drop
        if (Input.GetKeyDown(KeyCode.E))
        {
            if (heldObj == null)
            {
                Ray ray = new Ray(playerCamera.transform.position, playerCamera.transform.forward);

                // MODIFICA: Usa la LayerMask specifica per il pickup!
                if (Physics.Raycast(ray, out RaycastHit hit, pickupRange, draggableMask))
                {
                    // Check if specific object forbids pickup
                    CompanionCube cube = hit.transform.GetComponent<CompanionCube>();
                    if (cube != null && !cube.CanPickup) return;

                    // Non c'è più bisogno di controllare il Tag, 
                    // perché il raycast colpirà SOLO gli oggetti su draggableMask
                    PickupObject(hit.transform.gameObject);
                }
            }
            else DropObject();
        }
    }

    public GameObject GetHeldObject()
    {
        return heldObj;
    }

    public Transform GetHoldArea()
    {
        return holdArea;
    }

    // ===================== MOVIMENTO/JUMP =====================

    void GroundCheck()
    {   
        // Use RaycastAll to filter out held/recently dropped objects
        RaycastHit[] hits = Physics.RaycastAll(transform.position, Vector3.down, groundCheckDistance);
        
        foreach (RaycastHit hit in hits)
        {
            // Skip collision with self (if any)
            if (hit.collider.gameObject == gameObject) continue;
            
            // Skip currently held object
            if (heldObj != null && hit.collider.gameObject == heldObj) continue;

            // Skip recently dropped object (within last 2 seconds)
            if (_lastHeldObj != null && hit.collider.gameObject == _lastHeldObj)
            {
               if (Time.time - _lastDropTime < 2.0f) continue; 
            }

            // A valid ground was found
            _isGrounded = true;
            _hasJumped = false;
            return;
        }
        
        _isGrounded = false;
    }

    void ApplyMovement()
    {
        Vector3 input = new Vector3(_inputX, 0f, _inputZ);
        input = Vector3.ClampMagnitude(input, 1f);

        // Pre-calcolo restrizione se necessario
        Vector3 restrictionDir = Vector3.zero;
        if (heldObj != null && minAreaCollider != null)
        {
            Collider heldCol = heldObj.GetComponent<Collider>();
            if (heldCol != null && heldCol.bounds.Intersects(minAreaCollider.bounds))
            {
                // Calcola direzione 2D (XZ) verso l'oggetto
                restrictionDir = heldObj.transform.position - transform.position;
                restrictionDir.y = 0;
                restrictionDir.Normalize();

                // Force Repulsiva (sempre, terra o aria)
                if (heldObjRb != null)
                {
                    Vector3 repulsionDir = (heldObj.transform.position - minAreaCollider.bounds.center).normalized;
                    heldObjRb.AddForce(repulsionDir * repulsionForce, ForceMode.Acceleration);
                }
            }
        }

        if (_isGrounded)
        {
            // A terra: controllo completo
            Vector3 worldMove = transform.TransformDirection(input) * speed;

            // Applica restrizione
            if (restrictionDir != Vector3.zero)
            {
                float dot = Vector3.Dot(worldMove, restrictionDir);
                if (dot > 0) worldMove -= restrictionDir * dot;
            }

            _rb.linearVelocity = new Vector3(worldMove.x, _rb.linearVelocity.y, worldMove.z);
        }
        else
        {
            // In aria: controllo ridotto
            Vector3 worldMove = transform.TransformDirection(input) * speed * airControl;

            // Applica restrizione anche in aria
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

    void ApplyJumpForces()
    {
        if(_jumpPressed) _hasJumped = true;

        if (_jumpPressed && _isGrounded)
        {
            _rb.linearVelocity = new Vector3(_rb.linearVelocity.x, 0f, _rb.linearVelocity.z);
            _rb.AddForce(Vector3.up * jumpForce, ForceMode.Impulse);
        }

        if (_rb.linearVelocity.y < 0f)
        {
            _rb.linearVelocity += Vector3.up * Physics.gravity.y * (fallMultiplier - 1f) * Time.fixedDeltaTime;
        }
    }

    void HandleStepClimb()
    {
        Vector3 input = new Vector3(_inputX, 0f, _inputZ);
        if (input.sqrMagnitude < 0.1f) return;

        Vector3 moveDir = transform.TransformDirection(input).normalized;

        // Use collider bounds to find feet level
        // (Assuming pivot might not be at bottom, bounds.min.y is safer)
        float feetY = _playerCollider.bounds.min.y;
        Vector3 feetPos = new Vector3(transform.position.x, feetY, transform.position.z);

        // Check feet level (low obstacle check) - slightly above ground (0.1f)
        // Distance 0.6f assumes player radius approx 0.5f
        if (Physics.Raycast(feetPos + Vector3.up * 0.1f, moveDir, out RaycastHit hitLower, 0.6f))
        {
            // Check head level (step height check)
            // Scan slightly further (0.8f) to ensure we can actually clear it
            if (!Physics.Raycast(feetPos + Vector3.up * (stepOffset + 0.1f), moveDir, 0.8f))
            {
                // Clear above, climb
                // We add to position directly for a "snap" step effect
                _rb.position += Vector3.up * stepClimbSpeed * Time.fixedDeltaTime;
            }
        }
    }

    // ===================== PICKUP HELPERS =====================

    public void PickupObject(GameObject pickObj)
    {
        heldObjRb = pickObj.GetComponent<Rigidbody>();
        if (heldObjRb != null)
        {
            heldObjRb.useGravity = false;
            heldObjRb.linearDamping = 10f;
            heldObjRb.constraints = RigidbodyConstraints.FreezeRotation;
            heldObj = pickObj;

            // IGNORA COLLISIONI TRA PLAYER E OGGETTO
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

            // Notify Manager
            if (Managers.Player != null && Managers.Player is PlayerManager pm)
            {
                pm.SetHoldingObject(true);
            }

            _activeHoldArea = holdArea;
            _activeRotationSource = transform;
            _portalHoldActive = false;
        }
    }

    void DropObject()
    {
        if (heldObjRb != null)
        {
            if (heldObj != null)
            {
                // RIPRISTINA COLLISIONI PRIMA DI PERDERE RIFERIMENTO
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
                
                // Salva riferimento e tempo per logica Jump/GroundCheck
                _lastHeldObj = heldObj;
                _lastDropTime = Time.time;
            }

            heldObjRb.useGravity = true;
            heldObjRb.linearDamping = 0.1f;
            heldObjRb.constraints = RigidbodyConstraints.None;
            
            // Limit release velocity
            if (heldObjRb.linearVelocity.magnitude > maxThrowVelocity)
            {
                heldObjRb.linearVelocity = heldObjRb.linearVelocity.normalized * maxThrowVelocity;
            }

            heldObjRb.transform.parent = null;
            heldObj = null;
            heldObjRb = null;

            // Notify Manager
            if (Managers.Player != null && Managers.Player is PlayerManager pm)
            {
                pm.SetHoldingObject(false);
            }

            _activeHoldArea = holdArea;
            _activeRotationSource = transform;
            _portalHoldActive = false;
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

    void MoveDraggedObject()
    {
        if (_activeHoldArea == null || _activeRotationSource == null) return;

        if (Vector3.Distance(heldObj.transform.position, _activeHoldArea.position) > 0.05f)
        {
            Vector3 toTarget = (_activeHoldArea.position - heldObj.transform.position);
            heldObjRb.AddForce(toTarget * pickupForce, ForceMode.Acceleration);
        }

        Quaternion targetRot = _activeRotationSource.rotation;
        heldObjRb.MoveRotation(Quaternion.Lerp(heldObj.transform.rotation, targetRot, Time.fixedDeltaTime * 10f));
    }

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

    public void EndPortalHold()
    {
        if (!_portalHoldActive) return;

        _activeHoldArea = holdArea;
        _activeRotationSource = transform;
        _portalHoldActive = false;
    }

    // ===================== DEAD/RESUME =====================

    public void Stop()
    {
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
    public float HorizontalSpeed
    {
        get
        {
            if (_rb == null) return 0f;
            return new Vector3(_rb.linearVelocity.x, 0, _rb.linearVelocity.z).magnitude;
        }
    }

    public bool IsJumping => _hasJumped;
    public bool IsGrounded => _isGrounded;
    public bool IsFalling => _rb.linearVelocity.y < 5f;
}

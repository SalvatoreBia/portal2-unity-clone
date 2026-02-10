using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class FPSInput : MonoBehaviour
{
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

    // ===================== INPUT/STATE =====================

    void HandleMovementInput()
    {
        _inputX = Input.GetAxisRaw("Horizontal");
        _inputZ = Input.GetAxisRaw("Vertical");
        
        // Sprint con Shift (solo se abilitato nel livello corrente)
        _isSprinting = Input.GetKey(KeyCode.LeftShift) && IsSprintEnabledInCurrentLevel();
    }

    bool IsSprintEnabledInCurrentLevel()
    {
        string sceneName = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
        
        // La corsa è abilitata in tutti i livelli
        if (sceneName.StartsWith("Livello_"))
        {
            return true;
        }
        
        // Per scene di test o altre scene, la corsa è sempre disabilitata
        // (puoi cambiare questo comportamento se vuoi)
        return false;
    }

    void HandleJumpInput()
    {
        _jumpHeld = Input.GetButton("Jump");
        if (Input.GetButtonDown("Jump"))
        {
            _jumpPressed = true;
            _lastJumpPressTime = Time.time;
        }
    }

    // ===================== INTERAZIONE BOTTONE =====================

    void HandleButtonInteraction()
    {
        // Se sto trasportando un oggetto, NON posso premere il bottone
        if (heldObj != null) return;

        // Determina se stiamo guardando un PedestalButton entro distanza massima
        GameObject lookedButton = RaycastButton();

        int is_radio = 0;
        bool is_draggable = false;
        // Evidenziazione o UI hint potrebbe andare qui (opzionale)
        if (lookedButton != null)
        {
            PedestalButton pb = lookedButton.GetComponentInParent<PedestalButton>(); 

            if (pb != null)
            {
                _is_showing_tooltip = true;
                if (_eDownBuffered)
                {
                    pb.Press();
                    // Non settiamo _buttonHeld perché il bottone gestisce la sua animazione
                }
            } else if (lookedButton.CompareTag("Draggable")){
                _is_showing_tooltip = true;
                is_draggable = true;
            } else {
                _is_showing_tooltip = false;
            }

            Radio radio = lookedButton.GetComponentInParent<Radio>();
            if (radio != null){
                if (Input.GetKeyDown(KeyCode.M)) radio.TogglePlay();
                _is_showing_tooltip = true;
                is_radio = radio.IsPlaying() ? 2 : 1;
            }
        } else {
            _is_showing_tooltip = false;
        }
        if (_is_showing_tooltip) {
            if (heldObj != null) Managers.GameMenu.ShowTooltip("Press E to release"); 
            else if (is_radio == 2) Managers.GameMenu.ShowTooltip("Press M to mute | Press E to pick up");
            else if (is_radio == 1) Managers.GameMenu.ShowTooltip("Press M to unmute | Press E to pick up");
            else if (is_draggable) Managers.GameMenu.ShowTooltip("Press E to pick up");
            else Managers.GameMenu.ShowTooltip("Press E to press button");
        } else {
            Managers.GameMenu.HideTooltip();
        }
        // PRESS (Momentary)

        // Il resto della logica hold/release non serve più per il PedestalButton
    }

    /// <summary>
    /// Raycasts to find an object that can be pressed
    /// </summary>
    GameObject RaycastButton()
    {
        if (!playerCamera) return null;

        Ray ray = new Ray(playerCamera.transform.position, playerCamera.transform.forward);
        bool hitSomething = (buttonMask.value == 0)
            ? Physics.Raycast(ray, out RaycastHit hit, buttonMaxDistance)                             // nessun mask: colpisci tutto
            : Physics.Raycast(ray, out hit, buttonMaxDistance, buttonMask);                           // con mask: solo layer selezionati

        if (!hitSomething) return null;

        // Cerchiamo un PedestalButton direttamente o nei genitori
        //var button = hit.collider.GetComponentInParent<PedestalButton>();
        var gameObject = hit.collider.gameObject;
        return gameObject;
    }

    // ReleaseButton non serve più

    // ===================== PICKUP OGGETTI =====================

    void HandlePickupInput()
    {
        // Premi una volta E: pickup o drop
        if (Input.GetKeyDown(KeyCode.E))
        {
            if (heldObj == null)
            {
                // Usiamo il nuovo Raycast che supporta i portali
                if (PortalRaycast(out RaycastHit hit, out bool throughPortal, out Transform hitSourcePortal, out Transform hitDestPortal))
                {
                    // Check if specific object forbids pickup
                    CompanionCube cube = hit.transform.GetComponent<CompanionCube>();
                    if (cube != null && !cube.CanPickup) return;

                    // Pickup
                    PickupObject(hit.transform.gameObject);

                    // Se abbiamo preso l'oggetto ATTRAVERSO un portale, attiviamo la logica Valve-style
                    if (throughPortal)
                    {
                        // === VALVE-STYLE: L'oggetto è dall'altra parte del portale ===
                        // hitSourcePortal = portale vicino al player
                        // hitDestPortal = portale vicino all'oggetto
                        _heldObjectOnOppositeSide = true;
                        _heldObjectPortal = hitSourcePortal.gameObject;
                        
                        Debug.Log($"[FPSInput] Picked up object through portal. Object on opposite side. Portal: {_heldObjectPortal.name}");
                        
                        // Manteniamo anche il vecchio sistema per compatibilità (ma non lo usiamo attivamente)
                        _currentSourcePortal = hitSourcePortal;
                        _currentDestPortal = hitDestPortal;
                        _portalHoldActive = true;
                        
                        // NON usiamo più l'ancora remota, il sistema Valve-style gestisce tutto in MoveDraggedObject
                        _activeHoldArea = holdArea; // Usiamo la holdArea normale, la trasformazione avviene in MoveDraggedObject
                        _activeRotationSource = transform;
                    }
                    else
                    {
                        // Pickup diretto (non attraverso portale) - reset stato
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
    /// Esegue un raycast che può attraversare i portali.
    /// </summary>
    private bool PortalRaycast(out RaycastHit finalHit, out bool throughPortal, out Transform srcPortal, out Transform destPortal)
    {
        throughPortal = false;
        srcPortal = null;
        destPortal = null;
        finalHit = new RaycastHit();

        // 1. Raycast Iniziale - Usa RaycastAll per poter filtrare i cloni visuali
        Ray ray = new Ray(playerCamera.transform.position, playerCamera.transform.forward);
        
        // Combiniamo draggableMask e portalMask per colpire entrambi
        LayerMask combinedMask = draggableMask | portalMask;

        RaycastHit[] hits = Physics.RaycastAll(ray, pickupRange, combinedMask);
        // Ordina per distanza
        System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

        foreach (RaycastHit hit in hits)
        {
            // Caso A: Abbiamo colpito un oggetto prendibile direttamente
            if (((1 << hit.collider.gameObject.layer) & draggableMask) != 0)
            {
                // Verifica extra: non è un portale? (se i layer si sovrappongono)
                if (hit.collider.GetComponentInParent<PortalLogic>() == null)
                {
                    // Ignora i cloni visuali (hanno nome che termina con "_")
                    if (hit.collider.gameObject.name.EndsWith("_"))
                    {
                        continue; // Passa al prossimo hit
                    }
                    
                    finalHit = hit;
                    return true;
                }
            }

            // Caso B: Abbiamo colpito un portale (o superficie portabile con portale attivo)
            PortalLogic portalLogic = hit.collider.GetComponentInParent<PortalLogic>();
            // Fallback: cerca nei figli (a volte il collider è sul padre)
            if (portalLogic == null) portalLogic = hit.collider.GetComponentInChildren<PortalLogic>();

            if (portalLogic != null && portalLogic.IsActive())
            {
                GameObject otherPortalObj = portalLogic.GetOtherPortal();
                if (otherPortalObj != null)
                {
                    // Troviamo il portale di destinazione
                    PortalLogic otherLogic = otherPortalObj.GetComponent<PortalLogic>();
                    if (otherLogic != null && otherLogic.IsActive())
                    {
                        // Calcoliamo la trasformazione del raggio
                        Transform entryT = portalLogic.transform;
                        Transform exitT = otherPortalObj.transform;

                        // Punto di ingresso relativo
                        Vector3 hitPointLocal = entryT.InverseTransformPoint(hit.point);
                        // Punto di uscita relativo (mirroring X e Z standard Portal)
                        Vector3 exitPointLocal = new Vector3(-hitPointLocal.x, hitPointLocal.y, -hitPointLocal.z);
                        Vector3 rayStartPos = exitT.TransformPoint(exitPointLocal);

                        // Direzione relativa
                        // Ruotiamo la direzione di ingresso nel local space, poi la trasformiamo in uscita
                        Vector3 localDir = entryT.InverseTransformDirection(ray.direction);
                        // Il vettore in uscita deve essere ruotato di 180 gradi attorno all'UP del portale di destinazione
                        // Logica standard: OutDir = DestRot * 180Y * Inv(SrcRot) * InDir
                        // Oppure più semplicemente usando la trasformazione locale:
                        Vector3 localDirExit = new Vector3(-localDir.x, localDir.y, -localDir.z); 
                        Vector3 rayDir = exitT.TransformDirection(localDirExit);

                        // Distanza rimanente
                        float distanceLeft = pickupRange - hit.distance;

                        // 2. Raycast Secondario (dall'altra parte) - Usa RaycastAll per filtrare cloni
                        RaycastHit[] hits2 = Physics.RaycastAll(rayStartPos, rayDir, distanceLeft, draggableMask);
                        System.Array.Sort(hits2, (a, b) => a.distance.CompareTo(b.distance));

                        foreach (RaycastHit hit2 in hits2)
                        {
                            // Ignora i cloni visuali (hanno nome che termina con "_")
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

            // Skip portal surfaces so they don't count as ground
            if (hit.collider.GetComponentInParent<PortalLogic>() != null) continue;
            
            // Skip currently held object
            if (heldObj != null && hit.collider.gameObject == heldObj) continue;

            // Skip recently dropped object
            if (_lastHeldObj != null && hit.collider.gameObject == _lastHeldObj)
            {
               if (Time.time - _lastDropTime < DROPPED_OBJECT_IGNORE_TIME) continue; 
            }

            // A valid ground was found
            if (!_isGrounded)
            {
                // Only play land sound if falling fast enough (prevents micro-lands when walking down slopes)
                // And ensure we are actually moving down
                if (_rb.linearVelocity.y < -2.0f)
                {
                    Managers.Player.SoundCommunicator?.PlayLandSound();
                }
            }
            _isGrounded = true;
            _hasJumped = false;
            _lastGroundedMoment = Time.time;
            // Only clear the portal fall-speed cap when the player has actually settled.
            // Requirements to clear:
            // 1. Enough time has passed (PORTAL_CAP_MIN_DURATION) to allow a full oscillation
            // 2. Player velocity is nearly zero (actually resting, not mid-bounce)
            // This prevents the fallMultiplier (2.5x) from accelerating the player
            // during portal oscillations, preserving energy like cubes do.
            bool enoughTimePassed = Time.time - _portalFallSpeedCapSetTime > PORTAL_CAP_MIN_DURATION;
            bool velocityNearZero = Mathf.Abs(_rb.linearVelocity.y) < VELOCITY_NEAR_ZERO_THRESHOLD;
            if (enoughTimePassed && velocityNearZero)
            {
                ClearPortalFallSpeedCap();
            }
            // Reset FaithPlate launch solo quando effettivamente atterrato (velocità Y <= 0)
            // Evita reset prematuro mentre il player sta ancora salendo
            if (_launchedByFaithPlate && _rb.linearVelocity.y <= FAITHPLATE_LANDING_VELOCITY_THRESHOLD)
            {
                _launchedByFaithPlate = false;
            }
            return;
        }
        
        _isGrounded = false;
    }

    void ApplyMovement()
    {
        // Se lanciato dalla FaithPlate, ignora completamente l'input WASD
        if (_launchedByFaithPlate)
        {
            return;
        }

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

        // Calcola la velocità effettiva (con o senza sprint)
        float currentSpeed = _isSprinting ? speed * sprintSpeedMultiplier : speed;

        if (_isGrounded)
        {
            // A terra: accelerazione/decelerazione graduale per mantenere momentum
            Vector3 currentHorizontalVel = new Vector3(_rb.linearVelocity.x, 0f, _rb.linearVelocity.z);
            Vector3 targetMove = transform.TransformDirection(input) * currentSpeed;

            // Applica restrizione al target
            if (restrictionDir != Vector3.zero)
            {
                float dot = Vector3.Dot(targetMove, restrictionDir);
                if (dot > 0) targetMove -= restrictionDir * dot;
            }

            Vector3 newHorizontalVel;
            if (input.sqrMagnitude > INPUT_DEADZONE)
            {
                // C'è input: accelera verso la velocità target
                newHorizontalVel = Vector3.MoveTowards(currentHorizontalVel, targetMove, groundAcceleration * Time.fixedDeltaTime);
            }
            else
            {
                // Nessun input: decelera gradualmente (mantiene momentum per un po')
                newHorizontalVel = Vector3.MoveTowards(currentHorizontalVel, Vector3.zero, groundDeceleration * Time.fixedDeltaTime);
            }

            _rb.linearVelocity = new Vector3(newHorizontalVel.x, _rb.linearVelocity.y, newHorizontalVel.z);
        }
        else
        {
            // In aria: controllo ridotto ma mantiene momentum
            Vector3 worldMove = transform.TransformDirection(input) * currentSpeed * airControl;

            // Applica restrizione anche in aria
            if (restrictionDir != Vector3.zero)
            {
                float dot = Vector3.Dot(worldMove, restrictionDir);
                if (dot > 0) worldMove -= restrictionDir * dot;
            }
            
            Vector3 currentHorizontalVel = new Vector3(_rb.linearVelocity.x, 0f, _rb.linearVelocity.z);
            
            if (input.sqrMagnitude > INPUT_DEADZONE)
            {
                Vector3 targetVel = Vector3.Lerp(currentHorizontalVel, worldMove, Time.fixedDeltaTime * AIR_CONTROL_LERP_SPEED);
                _rb.linearVelocity = new Vector3(targetVel.x, _rb.linearVelocity.y, targetVel.z);
            }
        }
    }

    void ApplyJumpForces()
    {
        // Blocca salto se lanciato dalla FaithPlate
        if (_launchedByFaithPlate) return;
        
        // Coyote Time: permette di saltare per un breve momento dopo aver lasciato il terreno
        float timeSinceGrounded = Time.time - _lastGroundedMoment;
        bool canCoyoteJump = timeSinceGrounded < coyoteTime;
        
        // Jump Buffer: esegue il salto se è stato premuto poco prima di toccare terra
        float timeSinceJumpPress = Time.time - _lastJumpPressTime;
        bool hasBufferedJump = timeSinceJumpPress < jumpBufferTime;
        
        // Può saltare se: è a terra O è nel coyote time
        bool canJump = _isGrounded || canCoyoteJump;
        
        // Esegue il salto se: (pressed questo frame O buffered) E può saltare E non ha già saltato
        if ((_jumpPressed || hasBufferedJump) && canJump && !_hasJumped)
        {
            // Resetta velocità verticale per salto consistente
            _rb.linearVelocity = new Vector3(_rb.linearVelocity.x, 0f, _rb.linearVelocity.z);
            _rb.AddForce(Vector3.up * jumpForce, ForceMode.Impulse);
            Managers.Player.SoundCommunicator?.PlayJumpSound();
            
            _hasJumped = true;
            _lastJumpPressTime = -10f; // Invalida il buffer dopo aver usato il salto
            
            Debug.Log($"[Jump] Executed! Coyote: {canCoyoteJump}, Buffered: {hasBufferedJump}");
        }

        // Better Jump: caduta più rapida per un feel migliore (solo quando si scende)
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

    void HandleStepClimb()
    {
        Vector3 input = new Vector3(_inputX, 0f, _inputZ);
        if (input.sqrMagnitude < INPUT_DEADZONE_STEP) return;

        Vector3 moveDir = transform.TransformDirection(input).normalized;

        // Use collider bounds to find feet level
        // (Assuming pivot might not be at bottom, bounds.min.y is safer)
        float feetY = _playerCollider.bounds.min.y;
        Vector3 feetPos = new Vector3(transform.position.x, feetY, transform.position.z);

        // Check feet level (low obstacle check) - slightly above ground
        if (Physics.Raycast(feetPos + Vector3.up * FEET_RAYCAST_OFFSET, moveDir, out RaycastHit hitLower, FEET_RAYCAST_DISTANCE))
        {
            // Check head level (step height check)
            if (!Physics.Raycast(feetPos + Vector3.up * (stepOffset + FEET_RAYCAST_OFFSET), moveDir, STEP_RAYCAST_DISTANCE))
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
            Managers.GameMenu.ShowTooltip("Press E to release"); 
            Managers.Player.SoundCommunicator?.PlayHoldSound();

            // NON resettare lo stato qui - HandlePickupInput lo setta DOPO questa chiamata
            // se l'oggetto è stato preso attraverso un portale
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

            // Reset Valve-style portal state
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

    public void SetPortalFallSpeedCap(float speed)
    {
        _portalFallSpeedCapActive = true;
        _portalFallSpeedCap = Mathf.Max(0f, speed);
        _portalFallSpeedCapSetTime = Time.time;
        Debug.Log("[FPSInput] Portal fall-speed cap set: " + _portalFallSpeedCap);
    }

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
    /// Cleans up the hold state without accessing the held object's properties (which might be destroyed).
    /// Used when the held object is destroyed externally (e.g. Emancipation Grill).
    /// </summary>
    public void ForceClearHoldState()
    {
        heldObj = null;
        heldObjRb = null;
        _lastHeldObj = null;

        // Reset all portal holding flags
        _heldObjectOnOppositeSide = false;
        _heldObjectPortal = null;
        _portalHoldActive = false;
        _activeHoldArea = holdArea;
        _activeRotationSource = transform;
        _currentSourcePortal = null;
        _currentDestPortal = null;
        if (_remoteHoldAnchorObj != null) _remoteHoldAnchorObj.SetActive(false);

        // Notify Manager
        if (Managers.Player != null && Managers.Player is PlayerManager pm)
        {
            pm.SetHoldingObject(false);
        }

        Managers.Player.SoundCommunicator?.StopHoldSound();
    }

    void MoveDraggedObject()
    {
        if (_activeHoldArea == null) return; // rotation source può essere null se usiamo transform

        // --- VALVE-STYLE: Se l'oggetto è dall'altra parte di un portale ---
        if (_heldObjectOnOppositeSide && _heldObjectPortal != null)
        {
            // Trova il portale linked
            PortalLogic portalLogic = _heldObjectPortal.GetComponent<PortalLogic>();
            if (portalLogic != null && portalLogic.IsActive())
            {
                GameObject otherPortal = portalLogic.GetOtherPortal();
                if (otherPortal != null)
                {
                    // Calcola la posizione target attraverso la trasformazione del portale
                    // Il player è vicino a _heldObjectPortal, l'oggetto è vicino a otherPortal
                    Transform srcPortal = _heldObjectPortal.transform;
                    Transform dstPortal = otherPortal.transform;
                    
                    // Posizione del holdArea relativa al portale del player
                    Vector3 localHoldPos = srcPortal.InverseTransformPoint(holdArea.position);
                    // Mirror X e Z
                    Vector3 mirroredPos = new Vector3(-localHoldPos.x, localHoldPos.y, -localHoldPos.z);
                    // Trasforma nello spazio del portale di destinazione (dove sta l'oggetto)
                    Vector3 targetPos = dstPortal.TransformPoint(mirroredPos);
                    
                    // Calcola rotazione target
                    Quaternion srcRot = Quaternion.LookRotation(-srcPortal.forward, srcPortal.up);
                    Quaternion dstRot = Quaternion.LookRotation(dstPortal.forward, dstPortal.up);
                    Quaternion rotDelta = dstRot * Quaternion.Inverse(srcRot);
                    Quaternion targetRot = rotDelta * holdArea.rotation;
                    
                    // Applica forza verso il target (attraverso il portale)
                    if (Vector3.Distance(heldObj.transform.position, targetPos) > HOLD_POSITION_THRESHOLD)
                    {
                        Vector3 toTarget = (targetPos - heldObj.transform.position);
                        heldObjRb.AddForce(toTarget * pickupForce, ForceMode.Acceleration);
                    }
                    
                    heldObjRb.MoveRotation(Quaternion.Lerp(heldObj.transform.rotation, targetRot, Time.fixedDeltaTime * HOLD_ROTATION_LERP_SPEED));
                    return;
                }
            }
            
            // Se arriviamo qui, il portale non è più valido - drop the object
            Debug.Log("[FPSInput] Portal no longer valid while holding object on opposite side. Dropping.");
            DropObject();
            return;
        }

        // --- NUOVO: Aggiorna posizione Ancora Remota se necessario ---
        if (_portalHoldActive && _remoteHoldAnchorObj.activeSelf && _currentSourcePortal != null && _currentDestPortal != null)
        {
            // Calcoliamo dove deve essere l'ancora fantasma dall'altra parte
            // 1. Posizione della holdArea "vera" relativa al portale di entrata
            Vector3 localHoldPos = _currentSourcePortal.InverseTransformPoint(holdArea.position);
            // 2. Ruota di 180° su X e Z (mirroring standard dei portali)
            Vector3 mirroredPos = new Vector3(-localHoldPos.x, localHoldPos.y, -localHoldPos.z);
            // 3. Trasforma nello spazio del portale di uscita
            _remoteHoldAnchor.position = _currentDestPortal.TransformPoint(mirroredPos);
            
            // Aggiorna anche rotazione per allineamento
            Quaternion srcRot = Quaternion.LookRotation(-_currentSourcePortal.forward, _currentSourcePortal.up);
            Quaternion dstRot = Quaternion.LookRotation(_currentDestPortal.forward, _currentDestPortal.up);
            Quaternion rotDelta = dstRot * Quaternion.Inverse(srcRot);
            _remoteHoldAnchor.rotation = rotDelta * holdArea.rotation;
        }
        // -------------------------------------------------------------

        if (Vector3.Distance(heldObj.transform.position, _activeHoldArea.position) > HOLD_POSITION_THRESHOLD)
        {
            Vector3 toTarget = (_activeHoldArea.position - heldObj.transform.position);
            heldObjRb.AddForce(toTarget * pickupForce, ForceMode.Acceleration);
        }

        Transform rotSource = (_activeRotationSource != null) ? _activeRotationSource : transform;
        Quaternion finalTargetRot = rotSource.rotation;
        heldObjRb.MoveRotation(Quaternion.Lerp(heldObj.transform.rotation, finalTargetRot, Time.fixedDeltaTime * HOLD_ROTATION_LERP_SPEED));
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
        
        // Reset Remote Anchor
        _remoteHoldAnchorObj.SetActive(false);
        _currentSourcePortal = null;
        _currentDestPortal = null;
    }

    /// <summary>
    /// Restituisce true se stiamo tenendo un oggetto attraverso un portale (remote hold).
    /// </summary>
    public bool IsRemoteHoldActive()
    {
        return _portalHoldActive && _remoteHoldAnchorObj != null && _remoteHoldAnchorObj.activeSelf;
    }

    /// <summary>
    /// Chiamato quando un oggetto tenuto attraverso il portale (remote hold) completa
    /// l'attraversamento del portale e arriva dalla nostra parte.
    /// Questo trasferisce la presa al nuovo oggetto e disattiva il remote hold.
    /// </summary>
    public void TransferRemoteHoldToLocal(GameObject newObj)
    {
        if (!_portalHoldActive) return;

        // L'oggetto precedente viene distrutto dalla PropTeleportStrategy
        // Prendi il nuovo oggetto normalmente
        heldObj = newObj;
        heldObjRb = newObj.GetComponent<Rigidbody>();

        if (heldObjRb != null)
        {
            heldObjRb.useGravity = false;
            heldObjRb.linearDamping = 10f;
            heldObjRb.constraints = RigidbodyConstraints.FreezeRotation;
        }

        // Ignora collisioni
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

        // Ora l'oggetto è dalla nostra parte, torna alla holdArea normale
        _activeHoldArea = holdArea;
        _activeRotationSource = transform;
        _portalHoldActive = false;
        
        // Reset Remote Anchor
        _remoteHoldAnchorObj.SetActive(false);
        _currentSourcePortal = null;
        _currentDestPortal = null;
        
        // Reset Valve-style state
        _heldObjectOnOppositeSide = false;
        _heldObjectPortal = null;
    }

    // ===================== VALVE-STYLE PORTAL HOLD API =====================
    // Queste funzioni implementano il sistema di Portal di Valve per il tracking
    // degli oggetti che attraversano i portali mentre sono tenuti in mano.

    /// <summary>
    /// Chiamato quando un oggetto tenuto in mano attraversa un portale.
    /// Toggle lo stato "opposite side" come fa Portal di Valve.
    /// </summary>
    /// <param name="portal">Il portale attraversato (entrata se oggetto va via, uscita se torna)</param>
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
    /// Chiamato quando il PLAYER attraversa un portale mentre tiene un oggetto.
    /// </summary>
    /// <param name="exitPortal">Il portale di USCITA del player</param>
    public void OnPlayerTeleportedWithHeldObject(GameObject exitPortal)
    {
        if (heldObj == null) return;

        _heldObjectOnOppositeSide = !_heldObjectOnOppositeSide;

        if (_heldObjectOnOppositeSide)
        {
            // Il player ha attraversato, ma l'oggetto è rimasto indietro
            // Il portale di riferimento è quello di USCITA (il linked portal)
            _heldObjectPortal = exitPortal;
            Debug.Log($"[FPSInput] Player teleported. Held object stayed behind. Portal: {exitPortal?.name}");
        }
        else
        {
            // Player e oggetto sono di nuovo dalla stessa parte
            _heldObjectPortal = null;
            Debug.Log("[FPSInput] Player teleported. Held object back on same side.");
            
            // Aggiorna la posizione dell'oggetto per evitare compenetrazioni
            SnapHeldObjectToHoldArea();
        }
    }

    /// <summary>
    /// Restituisce true se l'oggetto tenuto è dall'altra parte di un portale rispetto al player.
    /// </summary>
    public bool IsHeldObjectOnOppositeSide()
    {
        return _heldObjectOnOppositeSide && heldObj != null;
    }

    /// <summary>
    /// Restituisce il portale che "connette" player e oggetto quando sono su lati opposti.
    /// </summary>
    public GameObject GetHeldObjectPortal()
    {
        return _heldObjectPortal;
    }

    /// <summary>
    /// Forza l'oggetto tenuto alla posizione del holdArea, usato dopo teleport.
    /// </summary>
    private void SnapHeldObjectToHoldArea()
    {
        if (heldObj == null || heldObjRb == null) return;
        
        heldObjRb.MovePosition(holdArea.position);
        heldObjRb.MoveRotation(holdArea.rotation);
    }

    /// <summary>
    /// Trasferisce la presa a un nuovo oggetto senza perdere lo stato di hold.
    /// Usato quando l'oggetto viene "clonato" attraverso il portale.
    /// NON distrugge l'oggetto precedente - questo deve essere fatto dal chiamante.
    /// </summary>
    public void TransferHoldToNewObject(GameObject newObj)
    {
        if (newObj == null) return;

        // Rimuovi collisioni ignorate dal vecchio oggetto
        if (heldObj != null)
        {
            Collider oldCol = heldObj.GetComponent<Collider>();
            if (_playerCollider != null && oldCol != null)
            {
                Physics.IgnoreCollision(_playerCollider, oldCol, false);
            }
        }

        // Aggiorna riferimenti
        heldObj = newObj;
        heldObjRb = newObj.GetComponent<Rigidbody>();

        if (heldObjRb != null)
        {
            heldObjRb.useGravity = false;
            heldObjRb.linearDamping = 10f;
            heldObjRb.constraints = RigidbodyConstraints.FreezeRotation;
        }

        // Ignora collisioni con il nuovo oggetto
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
    /// Reset completo dello stato di portal hold. Usato per cleanup.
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

    public void Stop()
    {
        Debug.LogError($"[FPS_INPUT_STOP] Player Stop() called! This disables player input. Stack trace: {System.Environment.StackTrace}");
        DropObject();
        _dead = true;

        Vector3 newLocalCamPos = new Vector3(
            playerCamera.transform.localPosition.x,
            CAMERA_DEAD_Y,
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
            CAMERA_ALIVE_Y,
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
    /// Chiamato dalla FaithPlate per bloccare l'input WASD durante il volo.
    /// L'input viene sbloccato automaticamente quando il player atterra o tocca un muro.
    /// </summary>
    public void SetLaunchedByFaithPlate(bool launched)
    {
        _launchedByFaithPlate = launched;
    }

    void OnCollisionEnter(Collision collision)
    {
        // Se lanciato dalla FaithPlate e tocchiamo qualcosa (muro), sblocca l'input
        if (_launchedByFaithPlate)
        {
            // Controlla se la collisione è prevalentemente orizzontale (muro)
            foreach (ContactPoint contact in collision.contacts)
            {
                // Se la normale è quasi orizzontale, è un muro
                if (Mathf.Abs(contact.normal.y) < WALL_NORMAL_THRESHOLD)
                {
                    _launchedByFaithPlate = false;
                    return;
                }
            }
        }
    }

    void OnCollisionStay(Collision collision)
    {
        // Se lanciato dalla FaithPlate e stiamo toccando qualcosa (muro), sblocca l'input
        if (_launchedByFaithPlate)
        {
            // Controlla se la collisione è prevalentemente orizzontale (muro)
            foreach (ContactPoint contact in collision.contacts)
            {
                // Se la normale è quasi orizzontale, è un muro
                if (Mathf.Abs(contact.normal.y) < WALL_NORMAL_THRESHOLD)
                {
                    _launchedByFaithPlate = false;
                    break;
                }
            }
        }

        // === Spinta oggetti draggable quando NON li stiamo tenendo in mano ===
        if (heldObj == null && (_inputX != 0 || _inputZ != 0))
        {
            GameObject otherObj = collision.gameObject;
            if (((1 << otherObj.layer) & draggableMask) != 0)
            {
                Rigidbody objRb = otherObj.GetComponent<Rigidbody>();
                if (objRb != null && !objRb.isKinematic)
                {
                    // Calcola direzione di spinta basata sul movimento del player
                    Vector3 pushDir = new Vector3(_inputX, 0f, _inputZ);
                    pushDir = transform.TransformDirection(pushDir);
                    pushDir.y = 0;
                    pushDir.Normalize();

                    // Applica forza all'oggetto proporzionale alla velocità del player
                    float pushForce = speed * PUSH_FORCE_MULTIPLIER;
                    objRb.AddForce(pushDir * pushForce, ForceMode.Force);
                }
            }
        }
    }

    public bool IsOnEmancipationGrill()
    {
        CapsuleCollider cc = (CapsuleCollider)_playerCollider;
        GetCapsulePoints(cc, out Vector3 point1, out Vector3 point2);
        
        return Physics.CheckCapsule(point1, point2, cc.radius, LayerMask.GetMask("EmancipationGrill"), QueryTriggerInteraction.Collide);
    }

    void GetCapsulePoints(CapsuleCollider cc, out Vector3 p1, out Vector3 p2)
    {
        float halfHeight = (cc.height /2f) - cc.radius;
        Vector3 direction = Vector3.up * halfHeight;

        p1 = cc.transform.position + cc.center + direction;
        p2 = cc.transform.position + cc.center - direction;
    }
}
using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class FPSInput : MonoBehaviour
{
    [Header("Pickup Settings")]
    [SerializeField] Transform holdArea;
    [SerializeField] Camera playerCamera;
    private GameObject heldObj;
    private Rigidbody heldObjRb;

    [Header("Physics Parameters")]
    [SerializeField] private float pickupRange = 2.5f;
    [SerializeField] private float pickupForce = 150.0f;

    [Header("Movement Parameters")]
    public float speed = 5.0f;
    [Range(0f, 1f)] public float airControl = 0.7f;

    [Header("Jump Parameters")]
    public float jumpForce = 4.0f;
    [SerializeField] private float groundCheckDistance = 1.1f;

    [Header("Better Jump")]
    [SerializeField] private float fallMultiplier = 2.5f;

    [SerializeField] private LayerMask draggableMask;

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
    private float _inputX;
    private float _inputZ;
    private bool _jumpPressed;
    private bool _jumpHeld;
    private bool _isGrounded;
    private bool _dead;

    void Start()
    {
        _rb = GetComponent<Rigidbody>();
        _rb.freezeRotation = true;
        _dead = false;

        // Se non è impostata la camera dall’Inspector, prova a recuperarla
        if (!playerCamera) playerCamera = Camera.main;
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

    // ===================== MOVIMENTO/JUMP =====================

    void GroundCheck()
    {
        _isGrounded = Physics.Raycast(transform.position, Vector3.down, groundCheckDistance);
    }

    void ApplyMovement()
    {
        Vector3 input = new Vector3(_inputX, 0f, _inputZ);
        input = Vector3.ClampMagnitude(input, 1f);

        if (_isGrounded)
        {
            // A terra: controllo completo della velocità
            Vector3 worldMove = transform.TransformDirection(input) * speed;
            _rb.linearVelocity = new Vector3(worldMove.x, _rb.linearVelocity.y, worldMove.z);
        }
        else
        {
            // In aria: mantieni il momentum e aggiungi controllo ridotto
            Vector3 worldMove = transform.TransformDirection(input) * speed * airControl;
            
            // Calcola la velocità orizzontale attuale
            Vector3 currentHorizontalVel = new Vector3(_rb.linearVelocity.x, 0f, _rb.linearVelocity.z);
            
            // Se c'è input, interpola verso la nuova direzione con airControl
            // Se non c'è input, mantieni il momentum
            if (input.sqrMagnitude > 0.01f)
            {
                // Aggiungi la forza di controllo aereo interpolando verso la velocità desiderata
                Vector3 targetVel = Vector3.Lerp(currentHorizontalVel, worldMove, Time.fixedDeltaTime * 10f);
                _rb.linearVelocity = new Vector3(targetVel.x, _rb.linearVelocity.y, targetVel.z);
            }
            // Altrimenti mantieni la velocità orizzontale corrente (momentum)
        }
    }

    void ApplyJumpForces()
    {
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
        }
    }

    void DropObject()
    {
        if (heldObjRb != null)
        {
            if (heldObj != null)
            {
                TeleportableObject teleportable = heldObj.GetComponent<TeleportableObject>();
                if (teleportable != null)
                {
                    teleportable.isHeld = false;
                }
            }

            heldObjRb.useGravity = true;
            heldObjRb.linearDamping = 0.1f;
            heldObjRb.constraints = RigidbodyConstraints.None;
            heldObjRb.transform.parent = null;
            heldObj = null;
            heldObjRb = null;

            // Notify Manager
            if (Managers.Player != null && Managers.Player is PlayerManager pm)
            {
                pm.SetHoldingObject(false);
            }
        }
    }

    void MoveDraggedObject()
    {
        if (Vector3.Distance(heldObj.transform.position, holdArea.position) > 0.05f)
        {
            Vector3 toTarget = (holdArea.position - heldObj.transform.position);
            heldObjRb.AddForce(toTarget * pickupForce, ForceMode.Acceleration);
        }

        Quaternion targetRot = transform.rotation;
        heldObjRb.MoveRotation(Quaternion.Lerp(heldObj.transform.rotation, targetRot, Time.fixedDeltaTime * 10f));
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
}

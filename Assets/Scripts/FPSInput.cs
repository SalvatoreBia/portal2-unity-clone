using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
/// <summary>
/// First-person character controller with object pickup and improved jump behaviour.
/// Handles movement, jumping (with better jump multipliers), and picking up/draging Rigidbody objects.
/// </summary>
public class FPSInput : MonoBehaviour
{
    [Header("Pickup Settings")]
    [SerializeField] Transform holdArea;
    [SerializeField] Camera playerCamera;
    private GameObject heldObj;
    private Rigidbody heldObjRb;

    [Header("Physics Parameters")]
    [SerializeField] private float pickupRange = 5.0f;
    [SerializeField] private float pickupForce = 150.0f;

    [Header("Movement Parameters")]
    public float speed = 6.0f;
    [Range(0f, 1f)] public float airControl = 0.6f;

    [Header("Jump Parameters")]
    public float jumpForce = 5.0f;
    [SerializeField] private float groundCheckDistance = 1.1f; // raycast distance from center downwards

    [Header("Better Jump")]
    [SerializeField] private float fallMultiplier = 2.5f;
    [SerializeField] private float lowJumpMultiplier = 2.0f;

    private Rigidbody _rb;
    private float _inputX;
    private float _inputZ;
    private bool _jumpPressed;
    private bool _jumpHeld;
    private bool _isGrounded;

    private bool _dead;

    /// <summary>
    /// Called on object initialization. Caches the Rigidbody and prevents automatic rotation.
    /// </summary>
    void Start()
    {
        _rb = GetComponent<Rigidbody>();
        _rb.freezeRotation = true;

        _dead = false;
    }

    /// <summary>
    /// Polls player input each frame: movement axes, jump input, and pickup/drop key.
    /// Performs a raycast to detect draggable objects when attempting to pick up.
    /// </summary>
    void Update()
    {

        if (_dead)
        {
            if (Input.GetKeyDown(KeyCode.E)) Resume();
            return;
        }

        // --- Movement input ---
        _inputX = Input.GetAxisRaw("Horizontal");
        _inputZ = Input.GetAxisRaw("Vertical");
        _jumpHeld = Input.GetButton("Jump");

        if (Input.GetButtonDown("Jump"))
            _jumpPressed = true;

        // --- Pickup / drop input ---
        if (Input.GetKeyDown(KeyCode.E))
        {
            if (heldObj == null)
            {
                Ray ray = new Ray(playerCamera.transform.position, playerCamera.transform.forward);
                if (Physics.Raycast(ray, out RaycastHit hit, pickupRange))
                {
                    if (hit.transform.gameObject.CompareTag("Draggable"))
                        PickupObject(hit.transform.gameObject);
                }
            }
            else DropObject();
        }
    }

    /// <summary>
    /// FixedUpdate performs physics updates: ground check, movement application, jumping and "better jump" modifiers.
    /// Also moves a held object toward the hold area using physics forces.
    /// </summary>
    void FixedUpdate()
    {
        if (_dead) return;

        // --- Ground check (raycast from center downward) ---
        _isGrounded = Physics.Raycast(transform.position, Vector3.down, groundCheckDistance);

        // --- Movement ---
        Vector3 input = new Vector3(_inputX, 0f, _inputZ);
        input = Vector3.ClampMagnitude(input, 1f);
        float currentSpeed = _isGrounded ? speed : speed * airControl;

        Vector3 worldMove = transform.TransformDirection(input) * currentSpeed;
        _rb.linearVelocity = new Vector3(worldMove.x, _rb.linearVelocity.y, worldMove.z);

        // --- Jump ---
        if (_jumpPressed && _isGrounded)
        {
            _rb.linearVelocity = new Vector3(_rb.linearVelocity.x, 0f, _rb.linearVelocity.z);
            _rb.AddForce(Vector3.up * jumpForce, ForceMode.Impulse);
        }

        // --- Better Jump ---
        if (_rb.linearVelocity.y < 0f)
        {
            // accelerate falling
            _rb.linearVelocity += Vector3.up * Physics.gravity.y * (fallMultiplier - 1f) * Time.fixedDeltaTime;
        }
        else if (_rb.linearVelocity.y > 0f && !_jumpHeld)
        {
            // shorter jump when the jump button is released early
            _rb.linearVelocity += Vector3.up * Physics.gravity.y * (lowJumpMultiplier - 1f) * Time.fixedDeltaTime;
        }

        if (heldObj != null)
            MoveDraggedObject();

        _jumpPressed = false;
    }

    // === PICKUP / DROP ===
    /// <summary>
    /// Attempts to pick up the specified GameObject by disabling gravity, increasing damping,
    /// freezing rotation and parenting it to the configured hold area.
    /// </summary>
    /// <param name="pickObj">The GameObject to pick up (expected to have a Rigidbody).</param>
    void PickupObject(GameObject pickObj)
    {
        heldObjRb = pickObj.GetComponent<Rigidbody>();
        if (heldObjRb != null)
        {
            heldObjRb.useGravity = false;
            heldObjRb.linearDamping = 10f;
            heldObjRb.constraints = RigidbodyConstraints.FreezeRotation;
            heldObjRb.transform.parent = holdArea;
            heldObj = pickObj;
        }
    }

    /// <summary>
    /// Drops the currently held object, restoring gravity, damping and constraints, and unparenting it.
    /// </summary>
    void DropObject()
    {
        if (heldObjRb != null)
        {
            heldObjRb.useGravity = true;
            heldObjRb.linearDamping = 0.1f;
            heldObjRb.constraints = RigidbodyConstraints.None;
            heldObjRb.transform.parent = null;
            heldObj = null;
            heldObjRb = null;
        }
    }

    /// <summary>
    /// Applies a force to the held object to pull it toward the hold area. If the object
    /// is already close enough, no force is applied.
    /// </summary>
    void MoveDraggedObject()
    {
        if (Vector3.Distance(heldObj.transform.position, holdArea.position) > 0.05f)
        {
            Vector3 toTarget = (holdArea.position - heldObj.transform.position);
            heldObjRb.AddForce(toTarget * pickupForce, ForceMode.Acceleration);
        }
    }

    public void Stop()
    {
        // drop whichever object we are holding
        DropObject();
        _dead = true;

        Vector3 newLocalCamPos = new Vector3(
            playerCamera.transform.localPosition.x,
            -0.6f,
            playerCamera.transform.localPosition.z
        );

        playerCamera.transform.localPosition = newLocalCamPos;

        MouseLook[] mls = GetComponentsInChildren<MouseLook>();
        foreach (MouseLook comp in mls)
        {
            comp.Stop();
        }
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
        foreach (MouseLook comp in mls)
        {
            comp.Resume();
        }

        Vector3 playerPos = new Vector3(0.0f, 1.1f, 0.0f);
        transform.position = playerPos;
    }
}

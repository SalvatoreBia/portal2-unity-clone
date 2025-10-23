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
    [SerializeField] private float pickupRange = 5.0f;
    [SerializeField] private float pickupForce = 150.0f;

    [Header("Movement Parameters")]
    public float speed = 6.0f;
    public float gravity = -9.8f;

    private Rigidbody _rb;

    void Start()
    {
        _rb = GetComponent<Rigidbody>();
        _rb.freezeRotation = true;
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.E))
        {
            if (heldObj == null)
            {
                Ray ray = new Ray(playerCamera.transform.position, playerCamera.transform.forward);
                if (Physics.Raycast(ray, out RaycastHit hit, pickupRange))
                {
                    if (hit.transform.gameObject.CompareTag("Draggable"))
                    {
                        PickupObject(hit.transform.gameObject);
                    }
                }
            }
            else
            {
                DropObject();
            }
        }

    }

    void FixedUpdate()
    {
        float deltaX = Input.GetAxis("Horizontal");
        float deltaZ = Input.GetAxis("Vertical");

        Vector3 movement = new Vector3(deltaX, 0, deltaZ);
        movement = Vector3.ClampMagnitude(movement, 1f);

        Vector3 moveDirection = transform.TransformDirection(movement) * speed;

        moveDirection.y = _rb.linearVelocity.y + gravity * Time.fixedDeltaTime;

        _rb.linearVelocity = moveDirection;

        if (heldObj != null)
        {
            MoveDraggedObject();
        }
    }

    void PickupObject(GameObject pickObj)
    {
        heldObjRb = pickObj.GetComponent<Rigidbody>();
        if (heldObjRb != null)
        {
            heldObjRb.useGravity = false;
            heldObjRb.linearDamping = 10;
            heldObjRb.constraints = RigidbodyConstraints.FreezeRotation;

            heldObjRb.transform.parent = holdArea;
            heldObj = pickObj;
        }
    }

    void DropObject()
    {
        if (heldObjRb != null)
        {
            heldObjRb.useGravity = true;
            heldObjRb.linearDamping = 1;
            heldObjRb.constraints = RigidbodyConstraints.None;

            heldObjRb.transform.parent = null;
            heldObj = null;
            heldObjRb = null;
        }
    }

    void MoveDraggedObject()
    {
        if (Vector3.Distance(heldObj.transform.position, holdArea.position) > 0.1f)
        {
            Vector3 moveDirection = (holdArea.position - heldObj.transform.position);
            heldObjRb.AddForce(moveDirection * pickupForce);
        }

    }

}

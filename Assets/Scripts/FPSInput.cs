using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class FPSInput : MonoBehaviour
{
    public float speed = 6.0f;
    public float gravity = -9.8f;

    private Rigidbody _rb;

    void Start()
    {
        _rb = GetComponent<Rigidbody>();
        _rb.freezeRotation = true;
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
    }
}

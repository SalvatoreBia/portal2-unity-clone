using UnityEngine;

public class PlayerAnimationCommunicator : MonoBehaviour
{
    private FPSInput fpsInput;
    private Rigidbody rb;
    
    [SerializeField] private Animator animator;

    void Start()
    {
        // Auto-detect components
        fpsInput = GetComponentInParent<FPSInput>();

        if (fpsInput != null)
            rb = fpsInput.GetComponent<Rigidbody>();
        else
            rb = GetComponentInParent<Rigidbody>();
    }

    void Update()
    {
        if (fpsInput == null || animator == null || rb == null) return;

        // 1. Speed (Horizontal magnitude)
        Vector3 horizontalVelocity = new Vector3(rb.linearVelocity.x, 0, rb.linearVelocity.z);
        float speed = horizontalVelocity.magnitude;
        animator.SetFloat("speed", speed);

        // 2. Jumping & Falling
        bool isGrounded = fpsInput.IsGrounded;
        float verticalY = rb.linearVelocity.y;

        // Jumping: Not grounded and moving up
        bool jumping = !isGrounded && verticalY > 0.1f;
        
        // Falling: Not grounded and moving down
        bool falling = !isGrounded && verticalY < -0.1f;

        animator.SetBool("jumping", jumping);
        animator.SetBool("falling", falling);

        animator.transform.localPosition = new Vector3(0, -1, 0);
    }
}

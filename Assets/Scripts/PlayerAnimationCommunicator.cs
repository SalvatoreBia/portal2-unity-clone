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
        if (Managers.Player == null || animator == null) return;

        // 1. Speed (from Manager)
        animator.SetFloat("speed", Managers.Player.MoveSpeed);

        // 2. Jumping & Grounded (from Manager)
        animator.SetBool("jumping", Managers.Player.IsJumping);
        animator.SetBool("grounded", Managers.Player.IsGrounded);
        animator.SetBool("falling", Managers.Player.IsFalling);

        animator.transform.localPosition = new Vector3(0, -1, 0);
    }
}

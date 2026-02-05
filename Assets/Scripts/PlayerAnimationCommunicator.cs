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
        animator.SetFloat("speed", Managers.Player.AnimationSpeed);

        // 2. Jumping, Falling, WalkForward (from Manager)
        animator.SetBool("jumping", Managers.Player.AnimationIsJumping);
        animator.SetBool("falling", Managers.Player.AnimationIsFalling);
        animator.SetBool("walk_forward", Managers.Player.AnimationWalkForward);
        
        // Removed: grounded (not requested strictly, and implied by falling/jumping logic if needed, 
        // typically 'falling' covers the air state for this specific request).
        // If 'grounded' is still needed by the animator controller transition, it should be kept, 
        // but the user specific request listed 4 parameters: speed, falling, jumping, walk_forward.
        // Assuming 'false se cammina verso dietro' implies walk_forward covers direction.

        animator.transform.localPosition = new Vector3(0, -1, 0);
    }
}

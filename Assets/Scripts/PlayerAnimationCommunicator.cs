using UnityEngine;

/// <summary>
/// Facilitates communication between the PlayerManager and the visual Animator component.
/// Maps player state variables to animator parameters and ensures correct visual positioning.
/// </summary>
public class PlayerAnimationCommunicator : MonoBehaviour
{
    /// <summary> Reference to the Animator component that controls player visuals. </summary>
    [SerializeField] private Animator animator;

    /// <summary>
    /// Synchronizes the animator's parameters with the player's current state on every frame.
    /// Also enforces a fixed local offset and rotation for the character model.
    /// </summary>
    void Update()
    {
        if (Managers.Player == null || animator == null) return;

        animator.SetFloat("speed", Managers.Player.AnimationSpeed);

        animator.SetBool("jumping", Managers.Player.AnimationIsJumping);
        animator.SetBool("falling", Managers.Player.AnimationIsFalling);
        animator.SetBool("walk_forward", Managers.Player.AnimationWalkForward);

        animator.transform.localPosition = new Vector3(0, -1, 0);
        animator.transform.localRotation = Quaternion.Euler(0, 0, 0);
    }
}


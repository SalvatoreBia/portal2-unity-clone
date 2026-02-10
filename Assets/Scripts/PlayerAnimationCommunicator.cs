using UnityEngine;

// Sincronizza i parametri dell'Animator con lo stato del player.
public class PlayerAnimationCommunicator : MonoBehaviour
{
    [SerializeField] private Animator animator;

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


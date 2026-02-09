using UnityEngine;

/// <summary>
/// Attached to object clones to detect when they are being pushed or interacted with.
/// This enables collision-based authority detection for physics synchronization between an object and its clone.
/// </summary>
public class CloneCollisionRelay : MonoBehaviour
{
    private const float MINIMUM_PUSH_VELOCITY = 0.1f;

    /// <summary>
    /// Indicates if the clone was pushed or collided with during the current physics frame.
    /// This is reset at the start of each FixedUpdate.
    /// </summary>
    public bool WasPushedThisFrame { get; private set; }
    
    /// <summary>
    /// The GameObject that is currently pushing or colliding with this clone.
    /// </summary>
    public GameObject PushingObject { get; private set; }

    /// <summary>
    /// Resets the push state at the beginning of each physics update.
    /// </summary>
    private void FixedUpdate()
    {
        WasPushedThisFrame = false;
        PushingObject = null;
    }

    /// <summary>
    /// Called every physics frame while a collision is maintained. 
    /// Detects if the player or another moving object is pushing the clone.
    /// </summary>
    /// <param name="collision">The collision data.</param>
    private void OnCollisionStay(Collision collision)
    {
        if (WasPushedThisFrame) return;

        if (collision.gameObject.CompareTag("Player"))
        {
            WasPushedThisFrame = true;
            PushingObject = collision.gameObject;
            return;
        }

        Rigidbody otherRb = collision.rigidbody;
        if (otherRb != null && !otherRb.isKinematic && otherRb.linearVelocity.magnitude > MINIMUM_PUSH_VELOCITY)
        {
            foreach (ContactPoint contact in collision.contacts)
            {
                Vector3 pushDir = contact.point - transform.position;
                if (Vector3.Dot(pushDir.normalized, contact.normal) < 0)
                {
                    WasPushedThisFrame = true;
                    PushingObject = collision.gameObject;
                    return;
                }
            }
        }
    }

    /// <summary>
    /// Called when a collision begins. Immediately checks the collision state.
    /// </summary>
    /// <param name="collision">The collision data.</param>
    private void OnCollisionEnter(Collision collision)
    {
        OnCollisionStay(collision);
    }
}

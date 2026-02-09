using UnityEngine;

/// <summary>
/// Attached to clones to detect when they are being pushed/interacted with.
/// This enables collision-based authority detection for physics synchronization.
/// </summary>
public class CloneCollisionRelay : MonoBehaviour
{
    private const float MINIMUM_PUSH_VELOCITY = 0.1f;

    /// <summary>
    /// True if the clone was pushed/collided with this physics frame.
    /// Reset at the start of each FixedUpdate.
    /// </summary>
    public bool WasPushedThisFrame { get; private set; }
    
    /// <summary>
    /// The GameObject that pushed this clone (if any).
    /// </summary>
    public GameObject PushingObject { get; private set; }

    private void FixedUpdate()
    {
        // Reset at start of physics frame
        WasPushedThisFrame = false;
        PushingObject = null;
    }

    private void OnCollisionStay(Collision collision)
    {
        // Skip if already flagged
        if (WasPushedThisFrame) return;

        // Detect if pushed by player
        if (collision.gameObject.CompareTag("Player"))
        {
            WasPushedThisFrame = true;
            PushingObject = collision.gameObject;
            return;
        }

        // Detect if pushed by another moving rigidbody
        Rigidbody otherRb = collision.rigidbody;
        if (otherRb != null && !otherRb.isKinematic && otherRb.linearVelocity.magnitude > MINIMUM_PUSH_VELOCITY)
        {
            // Check collision normal to see if it's actually pushing us
            foreach (ContactPoint contact in collision.contacts)
            {
                // If the contact normal is pointing into us, we're being pushed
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

    private void OnCollisionEnter(Collision collision)
    {
        // Also check on collision enter for immediate response
        OnCollisionStay(collision);
    }
}

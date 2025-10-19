using UnityEngine;

/// <summary>
/// Physics-based grabbable cube that follows the holder using a spring-damper system.
/// Implements IGrabbable interface for pickup and release mechanics.
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public class PortalCube : MonoBehaviour, IGrabbable
{
    [Header("Target Position in Front of Camera")]
    public float holdDistance = 0.9f; // Distance in front of holder
    public Vector3 localHoldOffset = new Vector3(0f, -0.25f, 0f); // Local offset from hold position

    [Header("Spring-PD Controller (Position)")]
    public float stiffness = 160f;      // Spring force strength
    public float dampingRatio = 1.3f;   // Damping ratio: 1.0 = critical, >1 = overdamped, <1 = underdamped
    public float maxAccel = 140f;       // Maximum acceleration limit
    public float maxSpeed = 16f;        // Maximum velocity limit

    [Header("Stabilization")]
    public float targetSmoothing = 0.12f; // Target position smoothing time
    public float leadTime = 0.05f;        // Predictive lead time to reduce lag
    public float deadZone = 0.02f;        // Distance tolerance for error correction

    [Header("Rotation (Smooth)")]
    public float rotFollowSpeed = 10f; // Rotation interpolation speed

    // Component references
    private Rigidbody rb;
    private Transform holder; // The transform holding this cube (usually the camera)
    private bool holding;     // Whether the cube is currently being held

    // Smoothing state
    private Vector3 smoothedTargetPos; // Exponentially smoothed target position
    private Vector3 lastHolderPos;     // Previous holder position for velocity calculation

    /// <summary>
    /// Whether this cube can be grabbed (always true for this implementation)
    /// </summary>
    public bool CanBeGrabbed => true;

    /// <summary>
    /// Initialize rigidbody with optimal settings for smooth physics interaction
    /// </summary>
    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        // Use continuous collision detection for fast-moving objects
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        // Interpolate for smoother visual motion
        rb.interpolation = RigidbodyInterpolation.Interpolate;
    }

    /// <summary>
    /// Called when the cube is grabbed by a holder
    /// </summary>
    /// <param name="newHolder">The transform that is grabbing this cube</param>
    public void OnGrab(Transform newHolder)
    {
        holder = newHolder;
        holding = true;
        rb.useGravity = false; // Disable gravity while held

        // Initialize tracking variables
        lastHolderPos = holder.position;
        smoothedTargetPos = ComputeRawTarget();
    }

    /// <summary>
    /// Called when the cube is released by the holder
    /// </summary>
    /// <param name="throwVelocity">The velocity to apply when releasing (for throwing)</param>
    public void OnRelease(Vector3 throwVelocity)
    {
        holding = false;
        rb.useGravity = true;             // Re-enable gravity
        rb.linearVelocity = throwVelocity; // Apply throw velocity
    }

    void FixedUpdate()
    {
        // Only update physics if currently being held
        if (!holding || holder == null) return;

        float dt = Time.fixedDeltaTime;

        // --- Calculate target position in front of camera ---
        Vector3 rawTarget = ComputeRawTarget();

        // Calculate holder velocity using finite difference
        Vector3 holderVel = (holder.position - lastHolderPos) / dt;
        lastHolderPos = holder.position;

        // Add predictive lead to reduce lag during fast movements
        rawTarget += holder.forward * (holderVel.magnitude * leadTime);

        // Apply exponential smoothing to target position for stability
        float a = 1f - Mathf.Exp(-dt / Mathf.Max(0.0001f, targetSmoothing));
        smoothedTargetPos = Vector3.Lerp(smoothedTargetPos, rawTarget, a);

        // --- PD (Proportional-Derivative) controller for position tracking ---
        // Calculate position error
        Vector3 xErr = smoothedTargetPos - rb.position;
        float mag = xErr.magnitude;
        // Apply dead zone to prevent jitter when very close to target
        if (mag < deadZone) xErr = Vector3.zero;

        // Calculate PD gains: natural frequency and damping coefficient
        float w = Mathf.Sqrt(stiffness); // Natural frequency (omega)
        float kd = 2f * dampingRatio * w; // Damping coefficient

        // Calculate velocity error
        Vector3 vErr = holderVel - rb.linearVelocity;
        // PD control law: acceleration = kp * position_error + kd * velocity_error
        Vector3 accelCmd = xErr * stiffness + vErr * kd;

        // Clamp acceleration to maximum allowed value
        if (accelCmd.sqrMagnitude > maxAccel * maxAccel)
            accelCmd = accelCmd.normalized * maxAccel;

        // Apply force (F = ma)
        rb.AddForce(accelCmd * rb.mass, ForceMode.Force);

        // Clamp linear velocity to prevent excessive speed
        if (rb.linearVelocity.sqrMagnitude > maxSpeed * maxSpeed)
            rb.linearVelocity = rb.linearVelocity.normalized * maxSpeed;

        // --- Smooth rotation to match holder orientation ---
        Quaternion targetRot = Quaternion.LookRotation(holder.forward, Vector3.up);
        rb.MoveRotation(Quaternion.Slerp(rb.rotation, targetRot, rotFollowSpeed * dt));
    }

    /// <summary>
    /// Computes the raw target position in world space based on holder's transform
    /// </summary>
    /// <returns>Target position in front of and offset from the holder</returns>
    Vector3 ComputeRawTarget()
    {
        // Calculate target position in holder's local space
        return holder.position
             + holder.forward * holdDistance        // Distance in front
             + holder.right * localHoldOffset.x     // Horizontal offset
             + holder.up * localHoldOffset.y        // Vertical offset
             + holder.forward * localHoldOffset.z;  // Additional forward offset
    }
}

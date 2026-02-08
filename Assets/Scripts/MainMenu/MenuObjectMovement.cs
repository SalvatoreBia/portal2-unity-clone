using UnityEngine;

/// <summary>
/// Controls the movement and rotation of menu objects, creating a floating and swaying effect.
/// Useful for main menu background elements or UI decorations.
/// </summary>
public class MenuObjectMovement : MonoBehaviour
{
    [Header("Movement Settings")]
    [Tooltip("Enable or disable position movement.")]
    public bool enableMovement = true;
    
    [Tooltip("General speed multiplier for the floating movement.")]
    public float movementSpeed = 1f;

    [Tooltip("Vertical floating distance (Y-axis amplitude).")]
    public float verticalRange = 0.5f;

    [Tooltip("Horizontal floating distance (X-axis amplitude).")]
    public float horizontalRange = 0.3f;

    [Tooltip("Time offset to desynchronize movement between different objects.")]
    public float movementTimeOffset = 0f;

    [Header("Sway Rotation Settings")]
    [Tooltip("Enable or disable pendulum-like swaying.")]
    public bool enableSway = true;

    [Tooltip("Speed multiplier for the swaying oscillation.")]
    public float swaySpeed = 1f;

    [Tooltip("Maximum sway angle in degrees.")]
    public float maxSwayAngle = 30f;

    [Tooltip("Axis around which the object sways (default is Z-axis).")]
    public Vector3 swayAxis = Vector3.forward;

    [Tooltip("Time offset to desynchronize swaying between different objects.")]
    public float swayTimeOffset = 0f;

    [Header("Continuous Rotation (Spin)")]
    [Tooltip("Enable continuous rotation around a specific axis.")]
    public bool enableContinuousRotation = false;

    [Tooltip("Axis of continuous rotation.")]
    public Vector3 continuousRotationAxis = Vector3.up;

    [Tooltip("Speed of continuous rotation (degrees per second).")]
    public float continuousRotationSpeed = 30f;

    [Tooltip("If true, randomizes the rotation axis and speed on Start.")]
    public bool useRandomParametersOnStart = false;

    [Tooltip("Minimum speed for random rotation.")]
    public float minRandomSpeed = 10f;

    [Tooltip("Maximum speed for random rotation.")]
    public float maxRandomSpeed = 50f;

    private Vector3 _startPosition;
    private Quaternion _startRotation;

    private void Start()
    {
        // Cache the initial transform data to use as a reference point.
        _startPosition = transform.position;
        _startRotation = transform.rotation;

        if (enableContinuousRotation && useRandomParametersOnStart)
        {
            continuousRotationAxis = Random.onUnitSphere;
            continuousRotationSpeed = Random.Range(minRandomSpeed, maxRandomSpeed);
        }
    }

    private void Update()
    {
        if (enableMovement)
        {
            HandleMovement();
        }

        // Handle all rotation logic (Sway + Continuous Rotation)
        HandleRotation();
    }

    /// <summary>
    /// Calculates and applies the floating position offset.
    /// </summary>
    private void HandleMovement()
    {
        float time = Time.time + movementTimeOffset;
        
        // Calculate new Y position using a Sine wave for smooth up/down motion.
        float newY = _startPosition.y + Mathf.Sin(time * movementSpeed) * verticalRange;

        // Calculate new X position using a Cosine wave for circular motion.
        float newX = _startPosition.x + Mathf.Cos(time * movementSpeed * 0.8f) * horizontalRange;

        transform.position = new Vector3(newX, newY, _startPosition.z);
    }

    /// <summary>
    /// Calculates and applies rotation (Sway + Continuous Rotation).
    /// </summary>
    private void HandleRotation()
    {
        // Start from the initial rotation
        Quaternion finalRotation = _startRotation;

        // 1. Apply Sway Rotation (Pendulum)
        if (enableSway)
        {
            float time = Time.time + swayTimeOffset;
            float angle = Mathf.Sin(time * swaySpeed) * maxSwayAngle;
            Quaternion swayRotation = Quaternion.AngleAxis(angle, swayAxis);
            finalRotation *= swayRotation;
        }

        // 2. Apply Continuous Rotation (Spin)
        if (enableContinuousRotation)
        {
            // Continuous rotation based on time since start
            float angle = Time.time * continuousRotationSpeed;
            Quaternion selfRotation = Quaternion.AngleAxis(angle, continuousRotationAxis);
            finalRotation *= selfRotation;
        }

        transform.rotation = finalRotation;
    }
}
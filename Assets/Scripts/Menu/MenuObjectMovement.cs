using UnityEngine;

/// <summary>
/// Controls the movement and rotation of menu objects, creating a floating and swaying effect.
/// Useful for main menu background elements or UI decorations.
/// </summary>
public class MenuObjectMovement : MonoBehaviour
{
    [Header("Movement Settings")]
    /// <summary>
    /// Whether the object should move its position over time.
    /// </summary>
    [Tooltip("Enable or disable position movement.")]
    public bool enableMovement = true;
    
    /// <summary>
    /// Multiplier for the speed of the floating position animation.
    /// </summary>
    [Tooltip("General speed multiplier for the floating movement.")]
    public float movementSpeed = 1f;

    /// <summary>
    /// Vertical amplitude of the floating movement.
    /// </summary>
    [Tooltip("Vertical floating distance (Y-axis amplitude).")]
    public float verticalRange = 0.5f;

    /// <summary>
    /// Horizontal amplitude of the floating movement.
    /// </summary>
    [Tooltip("Horizontal floating distance (X-axis amplitude).")]
    public float horizontalRange = 0.3f;

    /// <summary>
    /// Time offset to desynchronize position oscillations from other objects.
    /// </summary>
    [Tooltip("Time offset to desynchronize movement between different objects.")]
    public float movementTimeOffset = 0f;

    [Header("Sway Rotation Settings")]
    /// <summary>
    /// Whether the object should perform a pendulum-like swaying rotation.
    /// </summary>
    [Tooltip("Enable or disable pendulum-like swaying.")]
    public bool enableSway = true;

    /// <summary>
    /// Multiplier for the speed of the sway oscillation.
    /// </summary>
    [Tooltip("Speed multiplier for the swaying oscillation.")]
    public float swaySpeed = 1f;

    /// <summary>
    /// Maximum angle of the sway rotation in degrees.
    /// </summary>
    [Tooltip("Maximum sway angle in degrees.")]
    public float maxSwayAngle = 30f;

    /// <summary>
    /// Axis around which the sway rotation occurs.
    /// </summary>
    [Tooltip("Axis around which the object sways (default is Z-axis).")]
    public Vector3 swayAxis = Vector3.forward;

    /// <summary>
    /// Time offset to desynchronize swaying from other objects.
    /// </summary>
    [Tooltip("Time offset to desynchronize swaying between different objects.")]
    public float swayTimeOffset = 0f;

    [Header("Continuous Rotation (Spin)")]
    /// <summary>
    /// Whether the object should continuously rotate around an axis.
    /// </summary>
    [Tooltip("Enable continuous rotation around a specific axis.")]
    public bool enableContinuousRotation = false;

    /// <summary>
    /// Direct axis of the continuous rotation.
    /// </summary>
    [Tooltip("Axis of continuous rotation.")]
    public Vector3 continuousRotationAxis = Vector3.up;

    /// <summary>
    /// Speed of the continuous rotation in degrees per second.
    /// </summary>
    [Tooltip("Speed of continuous rotation (degrees per second).")]
    public float continuousRotationSpeed = 30f;

    /// <summary>
    /// If true, the rotation axis and speed are randomized when the object is initialized.
    /// </summary>
    [Tooltip("If true, randomizes the rotation axis and speed on Start.")]
    public bool useRandomParametersOnStart = false;

    /// <summary>
    /// Minimum possible speed when using randomized rotation.
    /// </summary>
    [Tooltip("Minimum speed for random rotation.")]
    public float minRandomSpeed = 10f;

    /// <summary>
    /// Maximum possible speed when using randomized rotation.
    /// </summary>
    [Tooltip("Maximum speed for random rotation.")]
    public float maxRandomSpeed = 50f;

    /// <summary>
    /// The starting position of the object, used as a pivot for movement.
    /// </summary>
    private Vector3 _startPosition;

    /// <summary>
    /// The starting rotation of the object, used as a pivot for swaying.
    /// </summary>
    private Quaternion _startRotation;

    /// <summary>
    /// Records initial transform state and handles optional randomization.
    /// </summary>
    private void Start()
    {
        _startPosition = transform.position;
        _startRotation = transform.rotation;

        if (enableContinuousRotation && useRandomParametersOnStart)
        {
            continuousRotationAxis = Random.onUnitSphere;
            continuousRotationSpeed = Random.Range(minRandomSpeed, maxRandomSpeed);
        }
    }

    /// <summary>
    /// Updates position and rotation every frame based on enabled settings.
    /// </summary>
    private void Update()
    {
        if (enableMovement)
        {
            HandleMovement();
        }

        HandleRotation();
    }

    /// <summary>
    /// Calculates and applies the floating position offset using sine and cosine waves.
    /// </summary>
    private void HandleMovement()
    {
        float time = Time.time + movementTimeOffset;
        
        float newY = _startPosition.y + Mathf.Sin(time * movementSpeed) * verticalRange;
        float newX = _startPosition.x + Mathf.Cos(time * movementSpeed * 0.8f) * horizontalRange;

        transform.position = new Vector3(newX, newY, _startPosition.z);
    }

    /// <summary>
    /// Calculates and applies various rotation components (Sway and Continuous Rotation).
    /// </summary>
    private void HandleRotation()
    {
        Quaternion finalRotation = _startRotation;

        if (enableSway)
        {
            float time = Time.time + swayTimeOffset;
            float angle = Mathf.Sin(time * swaySpeed) * maxSwayAngle;
            Quaternion swayRotation = Quaternion.AngleAxis(angle, swayAxis);
            finalRotation *= swayRotation;
        }

        if (enableContinuousRotation)
        {
            float angle = Time.time * continuousRotationSpeed;
            Quaternion selfRotation = Quaternion.AngleAxis(angle, continuousRotationAxis);
            finalRotation *= selfRotation;
        }

        transform.rotation = finalRotation;
    }
}
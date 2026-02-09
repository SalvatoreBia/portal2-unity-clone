using UnityEngine;

/// <summary>
/// Controls the procedural movement and rotation of the portal gun, including mouse sway,
/// walking bobbing effects, landing impact reaction, and shot recoil.
/// </summary>
public class PortalGunSway : MonoBehaviour
{
    [Header("References")]
    /// <summary> The player's Rigidbody, used to drive bobbing effects based on actual movement speed. </summary>
    [SerializeField] private Rigidbody playerRigidbody;

    [Header("General Settings")]
    /// <summary> If true, the gun will sway subtly based on mouse movement. </summary>
    public bool enableSway = true;
    /// <summary> If true, the gun will bob procedurally while walking or landing. </summary>
    public bool enableBobbing = true;

    [Header("Mouse Sway Settings")]
    /// <summary> Multiplier for the intensity of the mouse-driven sway. </summary>
    public float swayIntensity = 1.5f;
    /// <summary> Smoothing factor for rotation transitions. </summary>
    public float smoothRot = 8f;

    [Header("Walking Bobbing Settings")]
    /// <summary> Speed scale for the walking oscillation. </summary>
    public float walkBobSpeed = 2f;
    /// <summary> Amplitude of the walking oscillation. </summary>
    public float walkBobAmount = 0.05f;
    
    [Header("Landing Impact Settings")]
    /// <summary> Intensity of the downward dip when landing from a fall. </summary>
    public float landImpactIntensity = 0.1f;
    /// <summary> Speed at which the gun returns to center after an impact. </summary>
    public float landSmooth = 5f;

    [Header("Recoil Settings")]
    /// <summary> If true, shooting will trigger a procedural recoil effect. </summary>
    public bool enableRecoil = true;
    /// <summary> Maximum upward rotation applied during recoil. </summary>
    public float recoilRotAmount = 3f;
    /// <summary> Maximum backward displacement applied during recoil. </summary>
    public float recoilPosAmount = 0.05f;
    /// <summary> Speed at which the gun recovers from a recoil event. </summary>
    public float recoilSpeed = 10f;

    /// <summary> The recorded starting local position of the gun. </summary>
    private Vector3 _initialPos;
    /// <summary> The recorded starting local rotation of the gun. </summary>
    private Quaternion _initialRot;
    /// <summary> Accumulator for the procedural bobbing oscillation. </summary>
    private float _bobTimer;
    /// <summary> Records the player's vertical velocity from the previous frame to detect impacts. </summary>
    private float _lastVerticalVelocity;
    /// <summary> Current vertical offset applied by the landing impact effect. </summary>
    private float _impactOffset;

    /// <summary> Current pitch offset applied by the recoil effect. </summary>
    private float _currentRecoilRotX;
    /// <summary> Current longitudinal offset applied by the recoil effect. </summary>
    private float _currentRecoilZ;

    /// <summary>
    /// Initializes base positions and rotations.
    /// </summary>
    void Start()
    {
        _initialPos = transform.localPosition;
        _initialRot = transform.localRotation;

        if (playerRigidbody == null)
            Debug.LogWarning("Player Rigidbody not assigned to PortalGunSway! Procedural effects will be disabled.");
    }

    /// <summary>
    /// Orchestrates all procedural movement components if the player Rigidbody is present.
    /// </summary>
    void Update()
    {
        if (playerRigidbody == null) return;

        HandleRecoilRecovery();
        HandleSway();
        HandlePhysicalBob();
        HandleLandingImpact();
    }

    /// <summary>
    /// Calculates and applies mouse-driven sway rotation.
    /// </summary>
    private void HandleSway()
    {
        float mouseX = enableSway ? Input.GetAxis("Mouse X") * swayIntensity : 0f;
        float mouseY = enableSway ? Input.GetAxis("Mouse Y") * swayIntensity : 0f;

        Quaternion targetRotX = Quaternion.AngleAxis(-mouseY + _currentRecoilRotX, Vector3.right);
        Quaternion targetRotY = Quaternion.AngleAxis(mouseX, Vector3.up);
        Quaternion targetRotation = _initialRot * targetRotX * targetRotY;

        transform.localRotation = Quaternion.Slerp(transform.localRotation, targetRotation, Time.deltaTime * smoothRot);
    }

    /// <summary>
    /// Calculates and applies the walking bobbing animation based on Rigidbody velocity.
    /// Also handles the transition to the lowered/holstered position.
    /// </summary>
    private void HandlePhysicalBob()
    {
        HandleHoldAnimation();

        Vector3 vel = playerRigidbody.linearVelocity;
        float horizontalSpeed = new Vector2(vel.x, vel.z).magnitude;

        Vector3 finalOffset = Vector3.Lerp(holsteredOffset, Vector3.zero, _holdFactor);

        if (enableBobbing && horizontalSpeed > 0.1f)
        {
            _bobTimer += Time.deltaTime * (horizontalSpeed * walkBobSpeed * 0.5f);
            
            float offsetX = Mathf.Cos(_bobTimer) * walkBobAmount;
            float offsetY = Mathf.Sin(_bobTimer * 2f) * walkBobAmount;

            Vector3 targetPos = _initialPos + finalOffset + new Vector3(offsetX, offsetY + _impactOffset, _currentRecoilZ);
            
            transform.localPosition = Vector3.Lerp(transform.localPosition, targetPos, Time.deltaTime * 10f);
        }
        else
        {
            _bobTimer = 0;
            Vector3 targetPos = _initialPos + finalOffset + new Vector3(0, _impactOffset, _currentRecoilZ);
            transform.localPosition = Vector3.Lerp(transform.localPosition, targetPos, Time.deltaTime * 5f);
        }
    }

    /// <summary>
    /// Detects high-velocity landing impacts and triggers a procedural vertical dip.
    /// </summary>
    private void HandleLandingImpact()
    {
        float currentVerticalVel = playerRigidbody.linearVelocity.y;

        if (enableBobbing && _lastVerticalVelocity < -3.0f && currentVerticalVel >= -0.1f)
        {
            _impactOffset = -landImpactIntensity;
        }

        _impactOffset = Mathf.Lerp(_impactOffset, 0, Time.deltaTime * landSmooth);
        _lastVerticalVelocity = currentVerticalVel;
    }

    /// <summary>
    /// Smoothly recovers the gun's position and rotation after a recoil impulse.
    /// </summary>
    private void HandleRecoilRecovery()
    {
        _currentRecoilRotX = Mathf.Lerp(_currentRecoilRotX, 0, Time.deltaTime * recoilSpeed);
        _currentRecoilZ = Mathf.Lerp(_currentRecoilZ, 0, Time.deltaTime * recoilSpeed);
    }

    [Header("Hold Animation")]
    /// <summary> The local target position for the gun when it is lowered (e.g., when carrying an object). </summary>
    public Vector3 holsteredOffset = new Vector3(0, -0.5f, 0);
    /// <summary> Smoothing factor for the transition between raised and lowered states. </summary>
    public float holdSmooth = 5f;
    
    /// <summary> Current interpolation factor between raised (1.0) and lowered (0.0) states. </summary>
    private float _holdFactor = 1.0f;
    /// <summary> Tracks whether the gun should currently be in the raised position. </summary>
    private bool _isHoldingGun = true;

    /// <summary>
    /// Sets whether the gun should be raised or lowered.
    /// </summary>
    /// <param name="hold">True to raise the gun, false to lower it.</param>
    public void Hold(bool hold)
    {
        _isHoldingGun = hold;
    }

    /// <summary>
    /// Updates the raised/lowered factor over time.
    /// </summary>
    private void HandleHoldAnimation()
    {
        float target = _isHoldingGun ? 1.0f : 0.0f;
        _holdFactor = Mathf.Lerp(_holdFactor, target, Time.deltaTime * holdSmooth);
    }

    /// <summary>
    /// Triggers an immediate recoil impulse.
    /// </summary>
    public void Shot()
    {
        if (!enableRecoil) return;

        _currentRecoilRotX -= recoilRotAmount;
        _currentRecoilZ -= recoilPosAmount;
    }
}
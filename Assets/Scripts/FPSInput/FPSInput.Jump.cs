using UnityEngine;

/// <summary>
/// Partial class for FPSInput: handles jump input, ground check, coyote time,
/// jump buffer, better-jump feel, and portal fall-speed cap.
/// </summary>
public partial class FPSInput
{
    // ===================== INPUT =====================

    void HandleJumpInput()
    {
        _jumpHeld = Input.GetButton("Jump");
        if (Input.GetButtonDown("Jump"))
        {
            _jumpPressed = true;
            _lastJumpPressTime = Time.time;
        }
    }

    // ===================== GROUND CHECK =====================

    void GroundCheck()
    {   
        // Use RaycastAll to filter out held/recently dropped objects
        RaycastHit[] hits = Physics.RaycastAll(transform.position, Vector3.down, groundCheckDistance);
        
        foreach (RaycastHit hit in hits)
        {
            // Skip collision with self (if any)
            if (hit.collider.gameObject == gameObject) continue;

            // Skip portal surfaces so they don't count as ground
            if (hit.collider.GetComponentInParent<PortalLogic>() != null) continue;
            
            // Skip currently held object
            if (heldObj != null && hit.collider.gameObject == heldObj) continue;

            // Skip recently dropped object
            if (_lastHeldObj != null && hit.collider.gameObject == _lastHeldObj)
            {
               if (Time.time - _lastDropTime < DROPPED_OBJECT_IGNORE_TIME) continue; 
            }

            // A valid ground was found
            if (!_isGrounded)
            {
                // Only play land sound if falling fast enough (prevents micro-lands when walking down slopes)
                // And ensure we are actually moving down
                if (_rb.linearVelocity.y < -2.0f)
                {
                    Managers.Player.SoundCommunicator?.PlayLandSound();
                }
            }
            _isGrounded = true;
            _hasJumped = false;
            _lastGroundedMoment = Time.time;
            // Only clear the portal fall-speed cap when the player has actually settled.
            // Requirements to clear:
            // 1. Enough time has passed (PORTAL_CAP_MIN_DURATION) to allow a full oscillation
            // 2. Player velocity is nearly zero (actually resting, not mid-bounce)
            // This prevents the fallMultiplier (2.5x) from accelerating the player
            // during portal oscillations, preserving energy like cubes do.
            bool enoughTimePassed = Time.time - _portalFallSpeedCapSetTime > PORTAL_CAP_MIN_DURATION;
            bool velocityNearZero = Mathf.Abs(_rb.linearVelocity.y) < VELOCITY_NEAR_ZERO_THRESHOLD;
            if (enoughTimePassed && velocityNearZero)
            {
                ClearPortalFallSpeedCap();
            }
            // Reset FaithPlate launch solo quando effettivamente atterrato (velocità Y <= 0)
            // Evita reset prematuro mentre il player sta ancora salendo
            if (_launchedByFaithPlate && _rb.linearVelocity.y <= FAITHPLATE_LANDING_VELOCITY_THRESHOLD)
            {
                _launchedByFaithPlate = false;
            }
            return;
        }
        
        _isGrounded = false;
    }

    // ===================== JUMP FORCES =====================

    void ApplyJumpForces()
    {
        // Blocca salto se lanciato dalla FaithPlate
        if (_launchedByFaithPlate) return;
        
        // Coyote Time: permette di saltare per un breve momento dopo aver lasciato il terreno
        float timeSinceGrounded = Time.time - _lastGroundedMoment;
        bool canCoyoteJump = timeSinceGrounded < coyoteTime;
        
        // Jump Buffer: esegue il salto se è stato premuto poco prima di toccare terra
        float timeSinceJumpPress = Time.time - _lastJumpPressTime;
        bool hasBufferedJump = timeSinceJumpPress < jumpBufferTime;
        
        // Può saltare se: è a terra O è nel coyote time
        bool canJump = _isGrounded || canCoyoteJump;
        
        // Esegue il salto se: (pressed questo frame O buffered) E può saltare E non ha già saltato
        if ((_jumpPressed || hasBufferedJump) && canJump && !_hasJumped)
        {
            // Resetta velocità verticale per salto consistente
            _rb.linearVelocity = new Vector3(_rb.linearVelocity.x, 0f, _rb.linearVelocity.z);
            _rb.AddForce(Vector3.up * jumpForce, ForceMode.Impulse);
            Managers.Player.SoundCommunicator?.PlayJumpSound();
            
            _hasJumped = true;
            _lastJumpPressTime = -10f; // Invalida il buffer dopo aver usato il salto
            
            Debug.Log($"[Jump] Executed! Coyote: {canCoyoteJump}, Buffered: {hasBufferedJump}");
        }

        // Better Jump: caduta più rapida per un feel migliore (solo quando si scende)
        if (_rb.linearVelocity.y < 0f)
        {
            if (_portalFallSpeedCapActive)
            {
                float cap = Mathf.Max(0f, _portalFallSpeedCap);
                if (-_rb.linearVelocity.y > cap)
                {
                    _rb.linearVelocity = new Vector3(_rb.linearVelocity.x, -cap, _rb.linearVelocity.z);
                }
                return;
            }

            _rb.linearVelocity += Vector3.up * Physics.gravity.y * (fallMultiplier - 1f) * Time.fixedDeltaTime;
        }
    }

    // ===================== PORTAL FALL-SPEED CAP =====================

    public void SetPortalFallSpeedCap(float speed)
    {
        _portalFallSpeedCapActive = true;
        _portalFallSpeedCap = Mathf.Max(0f, speed);
        _portalFallSpeedCapSetTime = Time.time;
        Debug.Log("[FPSInput] Portal fall-speed cap set: " + _portalFallSpeedCap);
    }

    public void ClearPortalFallSpeedCap()
    {
        if (_portalFallSpeedCapActive)
        {
            Debug.Log("[FPSInput] Portal fall-speed cap cleared");
        }
        _portalFallSpeedCapActive = false;
        _portalFallSpeedCap = 0f;
    }

    // ===================== FAITHPLATE =====================

    /// <summary>
    /// Chiamato dalla FaithPlate per bloccare l'input WASD durante il volo.
    /// L'input viene sbloccato automaticamente quando il player atterra o tocca un muro.
    /// </summary>
    public void SetLaunchedByFaithPlate(bool launched)
    {
        _launchedByFaithPlate = launched;
    }
}

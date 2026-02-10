using UnityEngine;

/// <summary>
/// Partial class for FPSInput: handles horizontal movement, sprint, step climbing.
/// </summary>
public partial class FPSInput
{
    // ===================== INPUT =====================

    void HandleMovementInput()
    {
        _inputX = Input.GetAxisRaw("Horizontal");
        _inputZ = Input.GetAxisRaw("Vertical");
        
        // Sprint con Shift (solo se abilitato nel livello corrente)
        _isSprinting = Input.GetKey(KeyCode.LeftShift) && IsSprintEnabledInCurrentLevel();
    }

    bool IsSprintEnabledInCurrentLevel()
    {
        string sceneName = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
        
        // La corsa è abilitata in tutti i livelli
        if (sceneName.StartsWith("Livello_"))
        {
            return true;
        }
        
        // Per scene di test o altre scene, la corsa è sempre disabilitata
        // (puoi cambiare questo comportamento se vuoi)
        return false;
    }

    // ===================== MOVEMENT =====================

    void ApplyMovement()
    {
        // Se lanciato dalla FaithPlate, ignora completamente l'input WASD
        if (_launchedByFaithPlate)
        {
            return;
        }

        Vector3 input = new Vector3(_inputX, 0f, _inputZ);
        input = Vector3.ClampMagnitude(input, 1f);

        // Pre-calcolo restrizione se necessario
        Vector3 restrictionDir = Vector3.zero;
        if (heldObj != null && minAreaCollider != null)
        {
            Collider heldCol = heldObj.GetComponent<Collider>();
            if (heldCol != null && heldCol.bounds.Intersects(minAreaCollider.bounds))
            {
                // Calcola direzione 2D (XZ) verso l'oggetto
                restrictionDir = heldObj.transform.position - transform.position;
                restrictionDir.y = 0;
                restrictionDir.Normalize();

                // Force Repulsiva (sempre, terra o aria)
                if (heldObjRb != null)
                {
                    Vector3 repulsionDir = (heldObj.transform.position - minAreaCollider.bounds.center).normalized;
                    heldObjRb.AddForce(repulsionDir * repulsionForce, ForceMode.Acceleration);
                }
            }
        }

        // Calcola la velocità effettiva (con o senza sprint)
        float currentSpeed = _isSprinting ? speed * sprintSpeedMultiplier : speed;

        if (_isGrounded)
        {
            // A terra: accelerazione/decelerazione graduale per mantenere momentum
            Vector3 currentHorizontalVel = new Vector3(_rb.linearVelocity.x, 0f, _rb.linearVelocity.z);
            Vector3 targetMove = transform.TransformDirection(input) * currentSpeed;

            // Applica restrizione al target
            if (restrictionDir != Vector3.zero)
            {
                float dot = Vector3.Dot(targetMove, restrictionDir);
                if (dot > 0) targetMove -= restrictionDir * dot;
            }

            Vector3 newHorizontalVel;
            if (input.sqrMagnitude > INPUT_DEADZONE)
            {
                // C'è input: accelera verso la velocità target
                newHorizontalVel = Vector3.MoveTowards(currentHorizontalVel, targetMove, groundAcceleration * Time.fixedDeltaTime);
            }
            else
            {
                // Nessun input: decelera gradualmente (mantiene momentum per un po')
                newHorizontalVel = Vector3.MoveTowards(currentHorizontalVel, Vector3.zero, groundDeceleration * Time.fixedDeltaTime);
            }

            _rb.linearVelocity = new Vector3(newHorizontalVel.x, _rb.linearVelocity.y, newHorizontalVel.z);
        }
        else
        {
            // In aria: controllo ridotto ma mantiene momentum
            Vector3 worldMove = transform.TransformDirection(input) * currentSpeed * airControl;

            // Applica restrizione anche in aria
            if (restrictionDir != Vector3.zero)
            {
                float dot = Vector3.Dot(worldMove, restrictionDir);
                if (dot > 0) worldMove -= restrictionDir * dot;
            }
            
            Vector3 currentHorizontalVel = new Vector3(_rb.linearVelocity.x, 0f, _rb.linearVelocity.z);
            
            if (input.sqrMagnitude > INPUT_DEADZONE)
            {
                Vector3 targetVel = Vector3.Lerp(currentHorizontalVel, worldMove, Time.fixedDeltaTime * AIR_CONTROL_LERP_SPEED);
                _rb.linearVelocity = new Vector3(targetVel.x, _rb.linearVelocity.y, targetVel.z);
            }
        }
    }

    // ===================== STEP CLIMB =====================

    void HandleStepClimb()
    {
        Vector3 input = new Vector3(_inputX, 0f, _inputZ);
        if (input.sqrMagnitude < INPUT_DEADZONE_STEP) return;

        Vector3 moveDir = transform.TransformDirection(input).normalized;

        // Use collider bounds to find feet level
        // (Assuming pivot might not be at bottom, bounds.min.y is safer)
        float feetY = _playerCollider.bounds.min.y;
        Vector3 feetPos = new Vector3(transform.position.x, feetY, transform.position.z);

        // Check feet level (low obstacle check) - slightly above ground
        if (Physics.Raycast(feetPos + Vector3.up * FEET_RAYCAST_OFFSET, moveDir, out RaycastHit hitLower, FEET_RAYCAST_DISTANCE))
        {
            // Check head level (step height check)
            if (!Physics.Raycast(feetPos + Vector3.up * (stepOffset + FEET_RAYCAST_OFFSET), moveDir, STEP_RAYCAST_DISTANCE))
            {
                // Clear above, climb
                // We add to position directly for a "snap" step effect
                _rb.position += Vector3.up * stepClimbSpeed * Time.fixedDeltaTime;
            }
        }
    }
}

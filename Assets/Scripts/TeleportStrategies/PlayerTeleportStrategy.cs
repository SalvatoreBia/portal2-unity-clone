using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class PlayerTeleportStrategy : ITeleportStrategy
{
    private readonly TeleportableObject _context;
    private readonly float _teleportGraceDistance;
    
    private Vector3 _lastPosition;
    private Vector3 _oldLinearVelocity;
    private Vector3 _oldAngularVelocity;

    // Fix: Infinite loop detection
    private float _lastTeleportTime = -100f;
    private int _rapidTeleportCount = 0;

    private GameObject _phantom;
    
    // Portal tracking for LateUpdate sync
    private GameObject _currentFromPortal;
    private GameObject _currentToPortal;
    private int _currentFromPortalId = -1;  // FIX: Track instance ID per verifiche più sicure
    private int _currentToPortalId = -1;    // FIX: Track instance ID per verifiche più sicure
    private bool _isInPortalZone;
    
    // Fix: Cooldown to prevent teleport loops
    private float _teleportCooldownTime = 0f;
    private const float TELEPORT_COOLDOWN = 0.15f; 

    private Animator _phantomAnimator;
    private Animator _playerAnimator;

    private Coroutine _cameraLerpRoutine;
    private const float FLOOR_PORTAL_DOT_THRESHOLD = 0.85f;
    private const float FLOOR_CAMERA_LERP_TIME = 0.35f;
    private const float DEFAULT_CAMERA_LERP_TIME = 0.25f;
    private const float INFINITE_FALL_CAMERA_LERP_TIME = 0.05f; // Molto ridotto per cadute infinite
    private const float MIN_FLOOR_EXIT_SPEED = 3.0f;

    private readonly SoundSource _teleportSound;
    
    /// <summary>
    /// Helper statico per verificare se un GameObject è valido (non null, non distrutto, attivo).
    /// Cattura internamente qualsiasi MissingReferenceException.
    /// </summary>
    private static bool IsValidPortal(GameObject portal)
    {
        if (portal == null) return false;
        
        try
        {
            // Unity implicit bool: false per oggetti distrutti
            if (!portal) return false;
            
            // Check se attivo in hierarchy
            return portal.activeInHierarchy;
        }
        catch (System.Exception)
        {
            return false;
        }
    }
    
    /// <summary>
    /// Resetta completamente lo stato del portale in modo sicuro.
    /// </summary>
    private void ForceResetPortalState()
    {
        _isInPortalZone = false;
        _currentFromPortal = null;
        _currentToPortal = null;
        _currentFromPortalId = -1;
        _currentToPortalId = -1;
        
        if (_phantom != null)
        {
            try
            {
                _phantom.SetActive(false);
                Object.Destroy(_phantom);
            }
            catch (System.Exception) { }
            _phantom = null;
            _phantomAnimator = null;
        }
    }

    public PlayerTeleportStrategy(TeleportableObject context, float graceDistance)
    {
        _context = context;
        _teleportGraceDistance = graceDistance;
    }

    public void FixedUpdate()
    {
        // Player physics is handled by CharacterController, no sync needed
    }

    public void LateUpdate()
    {
        ValidatePortalLinks();

        // Sync Phantom visual position every frame if we are in the portal zone
        if (_isInPortalZone && _phantom != null)
        {
            // FIX: Usa IsValidPortal per check sicuri
            if (!IsValidPortal(_currentFromPortal) || !IsValidPortal(_currentToPortal))
            {
                Debug.LogWarning("[PLAYER_TELEPORT] Portal invalid in LateUpdate. Forcing reset.");
                ForceResetPortalState();
                return;
            }
            
            try
            {
                UpdatePhantom(_currentFromPortal, _currentToPortal);
                
                // Check if we are behind the portal before rendering to avoid seeing the wall
                {
                     Vector3 localPos = PortalLogic.InverseTransformPointStabilized(_currentFromPortal.GetComponent<PortalLogic>(), _context.transform.position);
                     // Threshold aumentata per gestire meglio cadute ad alta velocità
                     if (localPos.z < -0.02f) // Ridotto threshold per teletrasporto più rapido
                     {
                         Rigidbody rb = _context.GetComponent<Rigidbody>();
                         _oldLinearVelocity = rb.linearVelocity;
                         _oldAngularVelocity = rb.angularVelocity;
                         
                         PerformTeleport(_currentFromPortal, _currentToPortal);
                     }
                }
            }
            catch (System.Exception ex)
            {
                Debug.LogWarning($"[PLAYER_TELEPORT] Exception in LateUpdate: {ex.Message}. Forcing reset.");
                ForceResetPortalState();
            }
        }
        
        // Updated at the end of the frame for accurate delta calculation
        _lastPosition = _context.transform.position;
    }

    public void OnPortalEnter(GameObject fromPortal, GameObject toPortal)
    {
        Debug.Log($"[PLAYER_TELEPORT] OnPortalEnter called - FromPortal: {fromPortal?.name ?? "NULL"}, ToPortal: {toPortal?.name ?? "NULL"}");
        
        // FIX: Usa IsValidPortal per check sicuri
        if (!IsValidPortal(fromPortal))
        {
            Debug.LogWarning("[PLAYER_TELEPORT] OnPortalEnter: fromPortal invalid. Aborting.");
            return;
        }
        
        if (!IsValidPortal(toPortal))
        {
            Debug.LogWarning("[PLAYER_TELEPORT] OnPortalEnter: toPortal invalid. Aborting.");
            return;
        }
        
        try
        {
            Debug.Log($"[PLAYER_TELEPORT] Creating phantom for portals {fromPortal.name} -> {toPortal.name}");
            UpdatePhantom(fromPortal, toPortal);
            
            _currentFromPortal = fromPortal;
            _currentToPortal = toPortal;
            _currentFromPortalId = fromPortal.GetInstanceID();
            _currentToPortalId = toPortal.GetInstanceID();
            _isInPortalZone = true;
            Debug.Log($"[PLAYER_TELEPORT] OnPortalEnter complete. Player now in portal zone: {_isInPortalZone}");
        }
        catch (System.Exception ex)
        {
            Debug.LogWarning($"[PLAYER_TELEPORT] Exception in OnPortalEnter: {ex.Message}. Aborting.");
            ForceResetPortalState();
        }
    }

    public void OnPortalExit()
    {
        Debug.Log($"[PLAYER_TELEPORT] OnPortalExit called. Current phantom: {_phantom?.name ?? "NULL"}");
        ForceResetPortalState();
        Debug.Log("[PLAYER_TELEPORT] OnPortalExit complete. Player exited portal zone.");
    }

    public void OnPortalStay(GameObject fromPortal, GameObject toPortal)
    {
        // FIX: Usa IsValidPortal per check sicuri
        if (!IsValidPortal(fromPortal))
        {
            Debug.LogWarning("[PLAYER_TELEPORT] fromPortal invalid during OnPortalStay. Forcing exit.");
            ForceResetPortalState();
            return;
        }

        if (!IsValidPortal(toPortal))
        {
            Debug.LogWarning("[PLAYER_TELEPORT] toPortal invalid during OnPortalStay. Forcing exit.");
            ForceResetPortalState();
            return;
        }
        
        try
        {
            UpdatePhantom(fromPortal, toPortal);
            
            _currentFromPortal = fromPortal;
            _currentToPortal = toPortal;
            _currentFromPortalId = fromPortal.GetInstanceID();
            _currentToPortalId = toPortal.GetInstanceID();
            _isInPortalZone = true;

            // Calculate crossing detection using Unscaled Math
            Vector3 localPosNow = PortalLogic.InverseTransformPointStabilized(fromPortal.GetComponent<PortalLogic>(), _context.transform.position);
            Vector3 localPosLast = PortalLogic.InverseTransformPointStabilized(fromPortal.GetComponent<PortalLogic>(), _lastPosition);

            float currentPlayerDot = localPosNow.z;
            float lastPlayerDot = localPosLast.z;
            
            // Teleport when crossing the portal plane (Z=0) from positive to negative
            bool crossedPlane = (currentPlayerDot < 0.0f && lastPlayerDot >= 0.0f);
            
            // Fix: Use POSITION DELTA for movement direction check
            Vector3 positionDelta = _context.transform.position - _lastPosition;
            Vector3 localDelta = PortalLogic.InverseTransformDirectionStabilized(fromPortal.GetComponent<PortalLogic>(), positionDelta);
            bool movingThroughPortal = localDelta.z < -0.001f;
            
            // Threshold ridotta per facilitare il crossing durante cadute ad alta velocità
            bool clearCrossing = (currentPlayerDot < -0.02f && lastPlayerDot >= 0.0f); // Ridotto da -0.05f a -0.02f
            
            if (crossedPlane && (movingThroughPortal || clearCrossing))
            {
                Debug.Log($"[PLAYER_PORTAL_STAY_CROSSING] Crossing detected! currentDot: {currentPlayerDot:F3}, lastDot: {lastPlayerDot:F3}, crossedPlane: {crossedPlane}, moving: {movingThroughPortal}, clear: {clearCrossing}");
                Rigidbody rb = _context.GetComponent<Rigidbody>();
                _oldLinearVelocity = rb.linearVelocity;
                _oldAngularVelocity = rb.angularVelocity;

                PerformTeleport(fromPortal, toPortal);
            }
        }
        catch (System.Exception ex)
        {
            Debug.LogWarning($"[PLAYER_TELEPORT] Exception in OnPortalStay: {ex.Message}. Forcing reset.");
            ForceResetPortalState();
        }
    }

    public bool IsOnPortalSurface()
    {
        if (!_isInPortalZone) return false;

        // If the portal link is gone, reset to avoid stuck "in-portal" state.
        if (!IsValidPortal(_currentFromPortal) || !IsValidPortal(_currentToPortal))
        {
            ForceResetPortalState();
            return false;
        }

        // If we drifted away from the portal plane, force exit to avoid a stuck state.
        try
        {
            Vector3 localPos = PortalLogic.InverseTransformPointStabilized(_currentFromPortal.GetComponent<PortalLogic>(), _context.transform.position);
            if (Mathf.Abs(localPos.z) > _teleportGraceDistance)
            {
                ForceResetPortalState();
                return false;
            }
        }
        catch (System.Exception)
        {
            ForceResetPortalState();
            return false;
        }

        return true;
    }
    
    /// <summary>
    /// Verifica se il portale specificato è il portale di origine corrente per il teleport.
    /// Usato da PortalLogic per forzare l'uscita quando il link viene perso.
    /// </summary>
    public bool IsCurrentFromPortal(GameObject portal)
    {
        if (!_isInPortalZone) return false;
        if (portal == null) return false;
        if (_currentFromPortalId < 0) return false;
        
        try
        {
            // FIX: Confronta usando l'instance ID salvato, più sicuro
            return portal.GetInstanceID() == _currentFromPortalId;
        }
        catch (System.Exception)
        {
            return false;
        }
    }
    
    /// <summary>
    /// Verifica se il portale specificato è il portale di destinazione corrente per il teleport.
    /// Usato da PortalLogic per forzare l'uscita quando il portale di destinazione viene distrutto.
    /// </summary>
    public bool IsCurrentToPortal(GameObject portal)
    {
        if (!_isInPortalZone) return false;
        if (portal == null) return false;
        if (_currentToPortalId < 0) return false;
        
        try
        {
            // FIX: Confronta usando l'instance ID salvato, più sicuro
            return portal.GetInstanceID() == _currentToPortalId;
        }
        catch (System.Exception)
        {
            return false;
        }
    }

    private void ValidatePortalLinks()
    {
        if (!_isInPortalZone) return;

        // FIX: Usa IsValidPortal per check sicuri
        bool fromValid = IsValidPortal(_currentFromPortal);
        bool toValid = IsValidPortal(_currentToPortal);

        if (!fromValid || !toValid)
        {
            Debug.LogWarning($"[PLAYER_TELEPORT] Lost portal link in ValidatePortalLinks. fromValid: {fromValid}, toValid: {toValid}. Forcing reset.");
            ForceResetPortalState();
        }
    }
    
    private void PerformTeleport(GameObject fromPortal, GameObject toPortal)
    {
        Debug.Log($"[PLAYER_TELEPORT_PERFORM] Starting PerformTeleport - From: {fromPortal?.name ?? "NULL"}, To: {toPortal?.name ?? "NULL"}");
        
        // FIX: Usa IsValidPortal per check sicuri
        if (!IsValidPortal(toPortal))
        {
            Debug.LogWarning("[PLAYER_TELEPORT_PERFORM] Destination portal NOT VALID! Forcing reset.");
            ForceResetPortalState();
            return;
        }

        if (!IsValidPortal(fromPortal))
        {
            Debug.LogWarning("[PLAYER_TELEPORT_PERFORM] Source portal NOT VALID! Forcing reset.");
            ForceResetPortalState();
            return;
        }

        Debug.Log($"[PLAYER_TELEPORT_PERFORM] Portali validi, procedendo con Teleport...");
        Teleport(fromPortal, toPortal);
        
        Managers.Player.SoundCommunicator?.PlayWarpSound();

        // Fix: Set cooldown and update state immediately
        _teleportCooldownTime = Time.time + TELEPORT_COOLDOWN;
        _lastPosition = _context.transform.position;
        Debug.Log($"[PLAYER_TELEPORT_PERFORM] Teleport completato. Calling OnPortalEnter con portali invertiti: {toPortal.name} -> {fromPortal.name}");
        OnPortalEnter(toPortal, fromPortal);
    }

    private void Teleport(GameObject fromPortal, GameObject toPortal)
    {
        Debug.Log($"[PLAYER_TELEPORT_INNERMOST] Teleport() started - From: {fromPortal?.name}, To: {toPortal?.name}");
        
        // FIX: Usa IsValidPortal per check sicuri
        if (!IsValidPortal(fromPortal) || !IsValidPortal(toPortal))
        {
            Debug.LogWarning("[PlayerTeleportStrategy.Teleport] One or both portals are not valid!");
            ForceResetPortalState();
            return;
        }

        Debug.Log($"[PLAYER_TELEPORT_INNERMOST] Destroying old phantom if exists: {_phantom?.name ?? "NONE"}");
        if (_phantom != null)
        {
            try
            {
                _phantom.SetActive(false);
                Object.Destroy(_phantom);
            }
            catch (System.Exception) { }
            _phantom = null;
            _phantomAnimator = null;
        }

        Rigidbody rb = _context.GetComponent<Rigidbody>();

        FPSInput input = _context.GetComponent<FPSInput>();
        GameObject held = input.GetHeldObject();
        
        if (held != null)
        {
           TeleportableObject heldTeleportable = held.GetComponent<TeleportableObject>();
           if (heldTeleportable != null && heldTeleportable.Clone != null)
           {
               Object.Destroy(heldTeleportable.Clone);
               heldTeleportable.Clone = null;
           }
        }

        Transform cameraTransform = null;
        MouseLook cameraMouseLook = null;
        Quaternion cameraWorldRotation = Quaternion.identity;

        Camera playerCamera = _context.GetComponentInChildren<Camera>();
        if (playerCamera != null)
        {
            cameraTransform = playerCamera.transform;
            cameraWorldRotation = cameraTransform.rotation;
            cameraMouseLook = playerCamera.GetComponent<MouseLook>();
        }

        Quaternion srcFullRotation = fromPortal.GetComponent<PortalLogic>().GetStabilizedRotation();
        Quaternion destFullRotation = toPortal.GetComponent<PortalLogic>().GetStabilizedRotation();
        
        Quaternion portalDelta = destFullRotation * Quaternion.AngleAxis(180f, Vector3.up) * Quaternion.Inverse(srcFullRotation);

        // Rileva caduta infinita (pavimento->soffitto o soffitto->pavimento)
        bool isInfiniteFall = (IsFloorPortal(fromPortal.transform) && IsCeilingPortal(toPortal.transform)) ||
                               (IsCeilingPortal(fromPortal.transform) && IsFloorPortal(toPortal.transform));
        
        bool floorLerp = cameraTransform != null && ShouldLerpToFloor(fromPortal.transform, toPortal.transform);

        bool forceUpwardExit = false;
        bool forceDownwardExit = false;
        if (!floorLerp && cameraTransform != null)
        {
            forceUpwardExit = ShouldFlipCameraUp(fromPortal.transform, toPortal.transform, cameraWorldRotation);
            forceDownwardExit = !forceUpwardExit && ShouldFlipCameraDown(fromPortal.transform, toPortal.transform, cameraWorldRotation);
        }

        float srcY = srcFullRotation.eulerAngles.y;
        float destY = destFullRotation.eulerAngles.y;
        float playerY = _context.transform.eulerAngles.y;

        Quaternion srcRotation = Quaternion.Euler(0, srcY, 0);
        Quaternion destRotation = Quaternion.Euler(0, destY, 0);

        Quaternion rotDifference = destRotation * Quaternion.Inverse(srcRotation);

        Quaternion destFlip = Quaternion.Euler(0, 180, 0);

        Quaternion playerRotationY = Quaternion.Euler(0, playerY, 0);

        Quaternion finalRot = rotDifference * playerRotationY * destFlip;
        finalRot = Quaternion.Euler(0f, finalRot.eulerAngles.y, 0f);

        Vector3 targetPosition = PortalLogic.InverseTransformPointStabilized(fromPortal.GetComponent<PortalLogic>(), _context.transform.position);

        // Aumentato exitOffset per evitare collisioni durante cadute infinite
        const float defaultExitOffset = 0.30f; // Aumentato da 0.15f a 0.30f
        float exitOffset = defaultExitOffset;

        // Fix: Infinite loop detection
        // Used a counter to avoid false positives (e.g. just standing in the portal).
        // Only trigger "nudge" if we teleport rapidly multiple times in a row.
        float timeDelta = Time.time - _lastTeleportTime;
        if (timeDelta < 0.05f)
        {
            _rapidTeleportCount++;
        }
        else
        {
            _rapidTeleportCount = 0;
        }

        // Per cadute infinite, usa offset ancora più grande
        if (isInfiniteFall)
        {
            exitOffset = 0.40f; // Offset maggiore per cadute infinite
        }
        else if (_rapidTeleportCount > 2)
        {
             exitOffset = 0.35f; // Increased from 0.25f for better clearance
        }
        _lastTeleportTime = Time.time;

        targetPosition = new Vector3(
            -targetPosition.x,
            targetPosition.y,
            exitOffset
        );

        targetPosition = PortalLogic.TransformPointStabilized(toPortal.GetComponent<PortalLogic>(), targetPosition);

        _context.transform.SetPositionAndRotation(targetPosition, finalRot);
        Physics.SyncTransforms();
        
        // FIX: Restore collision with the source portal's wall
        // Teleportation bypasses OnTriggerExit, so we must explicitly restore collisions
        PortalLogic sourcePortalLogic = fromPortal.GetComponent<PortalLogic>();
        if (sourcePortalLogic != null)
        {
            Collider playerCollider = _context.GetComponent<Collider>();
            if (playerCollider != null)
            {
                sourcePortalLogic.RestoreCollisionForObject(playerCollider);
            }
        }

        if (cameraTransform != null)
        {
            Quaternion desiredCameraWorldRotation = portalDelta * cameraWorldRotation;
            bool overridePitch = false;
            float pitchOverride = 0f;

            if (forceUpwardExit)
            {
                overridePitch = true;
                pitchOverride = -90f;
            }
            else if (forceDownwardExit)
            {
                overridePitch = true;
                pitchOverride = 90f;
            }

            Vector3 flatForward = Vector3.ProjectOnPlane(desiredCameraWorldRotation * Vector3.forward, Vector3.up);
            if (flatForward.sqrMagnitude > 1e-4f)
            {
                flatForward.Normalize();
                float bodyYaw = Mathf.Atan2(flatForward.x, flatForward.z) * Mathf.Rad2Deg;
                Quaternion yawOnly = Quaternion.Euler(0f, bodyYaw, 0f);
                _context.transform.rotation = yawOnly;
                Physics.SyncTransforms();
            }
            else
            {
                Vector3 fallback = Vector3.ProjectOnPlane(_context.transform.forward, Vector3.up);
                if (fallback.sqrMagnitude > 1e-4f)
                {
                    fallback.Normalize();
                    float bodyYaw = Mathf.Atan2(fallback.x, fallback.z) * Mathf.Rad2Deg;
                    Quaternion yawOnly = Quaternion.Euler(0f, bodyYaw, 0f);
                    _context.transform.rotation = yawOnly;
                    Physics.SyncTransforms();
                }
            }

            Quaternion desiredCameraLocalRotation = Quaternion.Inverse(_context.transform.rotation) * desiredCameraWorldRotation;
            Vector3 desiredLocalEuler = desiredCameraLocalRotation.eulerAngles;
            float pitch = NormalizeAngle(desiredLocalEuler.x);
            if (overridePitch)
            {
                pitch = pitchOverride;
            }

            // Per cadute infinite, applica la rotazione immediatamente senza LERP
            if (isInfiniteFall)
            {
                // Nessun LERP per cadute infinite - applica immediatamente
                if (cameraMouseLook != null)
                {
                    cameraMouseLook.SetPitch(pitch);
                    Vector3 localEuler = cameraTransform.localEulerAngles;
                    localEuler.y = 0f;
                    localEuler.z = 0f;
                    cameraTransform.localEulerAngles = localEuler;
                }
                else
                {
                    cameraTransform.localRotation = Quaternion.Euler(pitch, 0f, 0f);
                }
            }
            else if (cameraMouseLook != null)
            {
                float targetPitch = floorLerp ? 0f : pitch;
                float duration = floorLerp ? FLOOR_CAMERA_LERP_TIME : DEFAULT_CAMERA_LERP_TIME;
                StartCameraPitchLerp(cameraTransform, cameraMouseLook, targetPitch, duration);
            }
            else
            {
                float targetPitch = floorLerp ? 0f : pitch;
                float duration = floorLerp ? FLOOR_CAMERA_LERP_TIME : DEFAULT_CAMERA_LERP_TIME;
                StartCameraPitchLerp(cameraTransform, null, targetPitch, duration);
            }
        }

        Vector3 newVelocity = TransformDirectionAcrossPortals(
            fromPortal.GetComponent<PortalLogic>(),
            toPortal.GetComponent<PortalLogic>(),
            _oldLinearVelocity);

        float entrySpeed = _oldLinearVelocity.magnitude;
        float targetSpeed = entrySpeed;
        // Apply minimum exit speed ONLY for floor portals (not ceiling)
        // This prevents the "gliding" effect when falling from ceiling portals
        if (IsFloorPortal(toPortal.transform))
        {
            targetSpeed = Mathf.Max(entrySpeed, MIN_FLOOR_EXIT_SPEED);
        }

        if (newVelocity.sqrMagnitude > 1e-6f)
        {
            newVelocity = newVelocity.normalized * targetSpeed;
        }
        else if (targetSpeed > 0f)
        {
            newVelocity = toPortal.transform.forward * targetSpeed;
        }

        rb.linearVelocity = newVelocity;
        rb.angularVelocity = TransformDirectionAcrossPortals(
            fromPortal.GetComponent<PortalLogic>(),
            toPortal.GetComponent<PortalLogic>(),
            _oldAngularVelocity);

        if (input != null)
        {
            // Apply fall speed cap only for portal loops (both floor OR both ceiling)
            // Don't cap when transitioning ceiling->floor (natural fall)
            bool bothFloor = IsFloorPortal(toPortal.transform) && IsFloorPortal(fromPortal.transform);
            bool bothCeiling = IsCeilingPortal(toPortal.transform) && IsCeilingPortal(fromPortal.transform);
            
            if (bothFloor || bothCeiling)
            {
                input.SetPortalFallSpeedCap(targetSpeed);
            }
            else
            {
                input.ClearPortalFallSpeedCap();
            }
        }

        // === VALVE-STYLE: Gestione oggetto tenuto in mano durante teleport del player ===
        if (input != null)
        {
            // Controlla se stiamo tenendo un oggetto
            GameObject heldObject = input.GetHeldObject();
            
            if (heldObject != null)
            {
                // Il player sta attraversando il portale con un oggetto in mano
                // Usa la logica Valve-style: toggle lo stato "opposite side"
                // toPortal = portale di USCITA del player
                input.OnPlayerTeleportedWithHeldObject(toPortal);
            }
            
            // Cleanup del vecchio sistema BackPhantom (compatibilità)
            if (BackPhantom.HasHeldObject())
            {
                input.EndPortalHold();
                BackPhantom.ClearHeldObject();
            }
        }
    }

    private void UpdatePhantom(GameObject fromPortal, GameObject toPortal)
    {
        // FIX: Usa IsValidPortal per controlli sicuri
        if (!IsValidPortal(fromPortal) || !IsValidPortal(toPortal))
        {
            Debug.LogWarning("[PLAYER_TELEPORT] UpdatePhantom aborted: portal reference invalid.");
            return;
        }

        try
        {
            if (_phantom == null)
            {
                CreatePhantom(fromPortal, toPortal);
            }

            if (_phantom == null) return; // CreatePhantom could fail if portals invalid

            CalculatePhantomTransform(fromPortal, toPortal, _context.transform, out Vector3 targetPos, out Quaternion newRotation);

            _phantom.transform.SetPositionAndRotation(targetPos, newRotation);
            
            SyncPhantomAnimations();
        }
        catch (System.Exception ex)
        {
            Debug.LogWarning($"[PLAYER_TELEPORT] Exception in UpdatePhantom: {ex.Message}");
        }
    }

    private void SyncPhantomAnimations()
    {
         if (_playerAnimator == null) _playerAnimator = _context.GetComponentInChildren<Animator>();
         if (_phantom == null) return;
         if (_phantomAnimator == null) _phantomAnimator = _phantom.GetComponentInChildren<Animator>();

         if (_playerAnimator != null && _phantomAnimator != null)
         {
             _phantomAnimator.SetFloat("speed", _playerAnimator.GetFloat("speed"));
             _phantomAnimator.SetBool("jumping", _playerAnimator.GetBool("jumping"));
             _phantomAnimator.SetBool("falling", _playerAnimator.GetBool("falling"));

             for (int i = 0; i < _playerAnimator.layerCount; i++)
             {
                 AnimatorStateInfo stateInfo = _playerAnimator.GetCurrentAnimatorStateInfo(i);
                 _phantomAnimator.Play(stateInfo.fullPathHash, i, stateInfo.normalizedTime);
             }

             _phantomAnimator.transform.localPosition = new Vector3(0, -1, 0);
         }
    }

    private void CalculatePhantomTransform(GameObject fromPortal, GameObject toPortal, Transform original, out Vector3 position, out Quaternion rotation)
    {
        position = Vector3.zero;
        rotation = Quaternion.identity;
        
        if (!IsValidPortal(fromPortal) || !IsValidPortal(toPortal) || original == null)
        {
            return;
        }

        try
        {
            // Calculate position relative to source portal
            Vector3 localPos = PortalLogic.InverseTransformPointStabilized(fromPortal.GetComponent<PortalLogic>(), original.position);
            
            // Mirror X and Z for the destination
            Vector3 targetLocalPos = new Vector3(-localPos.x, localPos.y, -localPos.z);
            position = PortalLogic.TransformPointStabilized(toPortal.GetComponent<PortalLogic>(), targetLocalPos);

            // Calculate rotation
            // Calculate rotation
            // Use Stabilized rotation calculation
            Quaternion src = fromPortal.GetComponent<PortalLogic>().GetStabilizedRotation();
            
            // For look rotation logic, we might need to adjust "up" based on stabilized basis
            // But GetStabilizedRotation already returns the correct quaternion basis.
            // However, the original code used LookRotation(-fwd, up).
            // Let's rely on the direct quaternion delta between stabilized rotations.
            
            Quaternion dst = toPortal.GetComponent<PortalLogic>().GetStabilizedRotation();
            Quaternion halfTurn = Quaternion.Euler(0, 180, 0); // Standard portal flip
            
            // Delta = Dst * Flip * Inv(Src)
            Quaternion delta = dst * halfTurn * Quaternion.Inverse(src);
            
            rotation = delta * original.rotation;
        }
        catch (System.Exception) { }
    }

    private void CreatePhantom(GameObject fromPortal, GameObject toPortal)
    {
        if (!IsValidPortal(fromPortal) || !IsValidPortal(toPortal))
        {
            Debug.LogWarning("[PLAYER_TELEPORT] CreatePhantom aborted: portal reference missing.");
            return;
        }

        CalculatePhantomTransform(fromPortal, toPortal, _context.transform, out Vector3 spawnPos, out Quaternion spawnRot);

        _phantom = Object.Instantiate(_context.gameObject, spawnPos, spawnRot);
        _phantom.name = _context.gameObject.name + "_Phantom";

        int clonedPlayerLayer = LayerMask.NameToLayer("ClonedPlayer");
        if (clonedPlayerLayer != -1)
        {
            SetLayerRecursively(_phantom, clonedPlayerLayer);
        }

        PortalGunSway weapon = _phantom.GetComponentInChildren<PortalGunSway>();
        if (weapon != null)
        {
            int clonedWeaponLayer = LayerMask.NameToLayer("ClonedWeapon");
            if (clonedWeaponLayer != -1)
            {
                SetLayerRecursively(weapon.gameObject, clonedWeaponLayer);
            }
        }

        // Strip components
        // We destroy all MonoBehaviours to stop logic.
        MonoBehaviour[] scripts = _phantom.GetComponentsInChildren<MonoBehaviour>();
        foreach (var script in scripts)
        {
            Object.Destroy(script);
        }

        // Destroy Physics
        Rigidbody[] rbs = _phantom.GetComponentsInChildren<Rigidbody>();
        foreach (var rb in rbs) Object.Destroy(rb);

        Collider[] cols = _phantom.GetComponentsInChildren<Collider>();
        foreach (var col in cols) Object.Destroy(col);

        CharacterController[] ccs = _phantom.GetComponentsInChildren<CharacterController>();
        foreach (var cc in ccs) Object.Destroy(cc);

        // Destroy Audio & Camera
        AudioListener[] als = _phantom.GetComponentsInChildren<AudioListener>();
        foreach (var al in als) Object.Destroy(al);
        
        AudioSource[] ass = _phantom.GetComponentsInChildren<AudioSource>();
        foreach (var audioSource in ass) Object.Destroy(audioSource);

        Camera[] cams = _phantom.GetComponentsInChildren<Camera>();
        foreach (var cam in cams) Object.Destroy(cam);
        
        // Keep Renderers and stack logic if needed, but for now we just keep the visual mesh.
    }

    private static Vector3 TransformDirectionAcrossPortals(PortalLogic fromPortal, PortalLogic toPortal, Vector3 direction)
    {
        Vector3 localDir = PortalLogic.InverseTransformDirectionStabilized(fromPortal, direction);
        localDir = new Vector3(-localDir.x, localDir.y, -localDir.z);
        return PortalLogic.TransformDirectionStabilized(toPortal, localDir);
    }

    private static bool IsFloorPortal(Transform portalTransform)
    {
        // Floor portal points upward (positive dot)
        float upDot = Vector3.Dot(portalTransform.forward, Vector3.up);
        return upDot > FLOOR_PORTAL_DOT_THRESHOLD;
    }
    
    private static bool IsCeilingPortal(Transform portalTransform)
    {
        // Ceiling portal points downward (negative dot)
        float upDot = Vector3.Dot(portalTransform.forward, Vector3.up);
        return upDot < -FLOOR_PORTAL_DOT_THRESHOLD;
    }

    private bool ShouldFlipCameraUp(Transform srcPortal, Transform destPortal, Quaternion cameraWorldRotation)
    {
        // NOTE: srcPortal/destPortal passed here are already Surfaces if called from Teleport()
        // But to be safe, we wrap them or assume caller handles it.
        // In this class, we only call this from Teleport where we already resolved Surfaces.
        // HOWEVER, the signature requires Transform. 
        // Let's just use GetSurface() inside to be robust against any call.

        const float HORIZONTAL_DOT_THRESHOLD = 0.85f;
        const float LOOK_DOWN_ANGLE_THRESHOLD = 15f;

        Vector3 srcForward = srcPortal.forward;
        Vector3 destForward = destPortal.forward;

        if (Mathf.Abs(Vector3.Dot(srcForward, Vector3.up)) < HORIZONTAL_DOT_THRESHOLD) return false;
        if (Mathf.Abs(Vector3.Dot(destForward, Vector3.up)) < HORIZONTAL_DOT_THRESHOLD) return false;

        Vector3 camForward = cameraWorldRotation * Vector3.forward;
        float angleToDown = Vector3.Angle(camForward, -srcForward);

        return angleToDown <= LOOK_DOWN_ANGLE_THRESHOLD;
    }

    private bool ShouldFlipCameraDown(Transform srcPortal, Transform destPortal, Quaternion cameraWorldRotation)
    {
        const float HORIZONTAL_DOT_THRESHOLD = 0.85f;
        const float LOOK_UP_ANGLE_THRESHOLD = 15f;

        Vector3 srcForward = srcPortal.forward;
        Vector3 destForward = destPortal.forward;

        if (Mathf.Abs(Vector3.Dot(srcForward, Vector3.up)) < HORIZONTAL_DOT_THRESHOLD) return false;
        if (Mathf.Abs(Vector3.Dot(destForward, Vector3.up)) < HORIZONTAL_DOT_THRESHOLD) return false;

        Vector3 camForward = cameraWorldRotation * Vector3.forward;
        float angleToUp = Vector3.Angle(camForward, srcForward);

        return angleToUp <= LOOK_UP_ANGLE_THRESHOLD;
    }

    private bool ShouldLerpToFloor(Transform srcPortal, Transform destPortal)
    {
        float dot = Vector3.Dot(destPortal.forward, Vector3.up);
        bool result = dot > FLOOR_PORTAL_DOT_THRESHOLD;
        return result;
    }

    private void StartCameraPitchLerp(Transform cameraTransform, MouseLook cameraMouseLook, float targetPitch, float duration)
    {
        if (_cameraLerpRoutine != null)
        {
            _context.StopCoroutine(_cameraLerpRoutine);
            _cameraLerpRoutine = null;
        }

        float startPitch = NormalizeAngle(cameraTransform.localEulerAngles.x);

        _cameraLerpRoutine = _context.StartCoroutine(LerpCameraPitch(cameraTransform, cameraMouseLook, targetPitch, duration));
    }

    private IEnumerator LerpCameraPitch(Transform cameraTransform, MouseLook cameraMouseLook, float targetPitch, float duration)
    {
        float startPitch = NormalizeAngle(cameraTransform.localEulerAngles.x);
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = duration <= 0f ? 1f : Mathf.Clamp01(elapsed / duration);
            float pitch = Mathf.LerpAngle(startPitch, targetPitch, t);
            ApplyCameraPitch(cameraTransform, cameraMouseLook, pitch);
            yield return null;
        }

        ApplyCameraPitch(cameraTransform, cameraMouseLook, targetPitch);
        _cameraLerpRoutine = null;
    }

    private void ApplyCameraPitch(Transform cameraTransform, MouseLook cameraMouseLook, float pitch)
    {
        if (cameraMouseLook != null)
        {
            cameraMouseLook.SetPitch(pitch);
            Vector3 localEuler = cameraTransform.localEulerAngles;
            localEuler.y = 0f;
            localEuler.z = 0f;
            cameraTransform.localEulerAngles = localEuler;
        }
        else
        {
            cameraTransform.localRotation = Quaternion.Euler(pitch, 0f, 0f);
        }
    }

    private static float NormalizeAngle(float angle)
    {
        while (angle > 180f) angle -= 360f;
        while (angle < -180f) angle += 360f;
        return angle;
    }

    private static void SetLayerRecursively(GameObject obj, int newLayer)
    {
        if (obj == null) return;
        obj.layer = newLayer;
        foreach (Transform child in obj.transform)
        {
            if (child != null) SetLayerRecursively(child.gameObject, newLayer);
        }
    }
}

using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class PlayerTeleportStrategy : ITeleportStrategy
{
    /// <summary>The teleportable object this strategy is attached to.</summary>
    private readonly TeleportableObject _context;
    
    /// <summary>Distance threshold to maintain the "inside-portal" state.</summary>
    private readonly float _teleportGraceDistance;
    
    /// <summary>Position from the previous frame used for crossing detection.</summary>
    private Vector3 _lastPosition;
    
    /// <summary>Saved velocity before teleporting.</summary>
    private Vector3 _oldLinearVelocity;
    
    /// <summary>Saved angular velocity before teleporting.</summary>
    private Vector3 _oldAngularVelocity;

    /// <summary>Timestamp of the last teleport for infinite loop detection.</summary>
    private float _lastTeleportTime = -100f;
    
    /// <summary>Counter for rapid consecutive teleports.</summary>
    private int _rapidTeleportCount = 0;

    /// <summary>Visual clone of the player for cross-portal rendering.</summary>
    private GameObject _phantom;
    
    /// <summary>The portal being entered.</summary>
    private GameObject _currentFromPortal;
    
    /// <summary>The destination portal.</summary>
    private GameObject _currentToPortal;
    
    /// <summary>Instance ID of the source portal for safe verification.</summary>
    private int _currentFromPortalId = -1;
    
    /// <summary>Instance ID of the destination portal for safe verification.</summary>
    private int _currentToPortalId = -1;
    
    /// <summary>True if the player is currently within a portal trigger zone.</summary>
    private bool _isInPortalZone;
    
    /// <summary>Time at which the next teleport can occur.</summary>
    private float _teleportCooldownTime = 0f;
    
    /// <summary>Cooldown duration between teleports.</summary>
    private const float TELEPORT_COOLDOWN = 0.15f; 

    /// <summary>Animator component on the phantom object.</summary>
    private Animator _phantomAnimator;
    
    /// <summary>Animator component on the player object.</summary>
    private Animator _playerAnimator;

    /// <summary>Reference to the active camera pitch lerp coroutine.</summary>
    private Coroutine _cameraLerpRoutine;
    
    /// <summary>Dot product threshold to identify floor or ceiling portals.</summary>
    private const float FLOOR_PORTAL_DOT_THRESHOLD = 0.85f;
    
    /// <summary>Time taken to smooth the camera pitch when exiting a portal.</summary>
    private const float FLOOR_CAMERA_LERP_TIME = 0.35f;
    
    /// <summary>Minimum speed when exiting a floor portal to ensure clear exit.</summary>
    private const float MIN_FLOOR_EXIT_SPEED = 3.0f;

    /// <summary>Sound source for teleportation effects.</summary>
    private readonly SoundSource _teleportSound;
    
    /// <summary>
    /// Checks if a portal GameObject is valid (not null, not destroyed, and active).
    /// </summary>
    /// <param name="portal">The portal GameObject to validate.</param>
    /// <returns>True if the portal is valid and active.</returns>
    private static bool IsValidPortal(GameObject portal)
    {
        if (portal == null) return false;
        
        try
        {
            if (!portal) return false;
            return portal.activeInHierarchy;
        }
        catch (System.Exception)
        {
            return false;
        }
    }
    
    /// <summary>
    /// Completely resets the portal state, clearing portal references and destroying the phantom.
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

    /// <summary>
    /// Initializes a new instance of the PlayerTeleportStrategy.
    /// </summary>
    /// <param name="context">The teleportable context.</param>
    /// <param name="graceDistance">The distance threshold for portal interaction.</param>
    public PlayerTeleportStrategy(TeleportableObject context, float graceDistance)
    {
        _context = context;
        _teleportGraceDistance = graceDistance;
    }

    /// <summary>
    /// Updates physics state. Player physics is handled by CharacterController, so no direct synchronization is needed here.
    /// </summary>
    public void FixedUpdate()
    {
    }

    /// <summary>
    /// Updates the portal phantom position and detects teleportation crossing.
    /// </summary>
    public void LateUpdate()
    {
        ValidatePortalLinks();

        if (_isInPortalZone && _phantom != null)
        {
            if (!IsValidPortal(_currentFromPortal) || !IsValidPortal(_currentToPortal))
            {
                Debug.LogWarning("[PLAYER_TELEPORT] Portal invalid in LateUpdate. Forcing reset.");
                ForceResetPortalState();
                return;
            }
            
            try
            {
                UpdatePhantom(_currentFromPortal, _currentToPortal);
                
                {
                     Vector3 localPos = PortalLogic.InverseTransformPointStabilized(_currentFromPortal.GetComponent<PortalLogic>(), _context.transform.position);
                     if (localPos.z < -0.02f) 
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
        
        _lastPosition = _context.transform.position;
    }

    /// <summary>
    /// Initializes portal transition when entering a portal's trigger volume.
    /// </summary>
    /// <param name="fromPortal">The portal being entered.</param>
    /// <param name="toPortal">The target destination portal.</param>
    public void OnPortalEnter(GameObject fromPortal, GameObject toPortal)
    {
        Debug.Log($"[PLAYER_TELEPORT] OnPortalEnter called - FromPortal: {fromPortal?.name ?? "NULL"}, ToPortal: {toPortal?.name ?? "NULL"}");
        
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

    /// <summary>
    /// Handles cleanup when the player leaves a portal's trigger volume.
    /// </summary>
    public void OnPortalExit()
    {
        Debug.Log($"[PLAYER_TELEPORT] OnPortalExit called. Current phantom: {_phantom?.name ?? "NULL"}");
        ForceResetPortalState();
        Debug.Log("[PLAYER_TELEPORT] OnPortalExit complete. Player exited portal zone.");
    }

    /// <summary>
    /// Processes crossing detection while the player stays within the portal trigger.
    /// </summary>
    /// <param name="fromPortal">The current source portal.</param>
    /// <param name="toPortal">The destination portal.</param>
    public void OnPortalStay(GameObject fromPortal, GameObject toPortal)
    {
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

            Vector3 localPosNow = PortalLogic.InverseTransformPointStabilized(fromPortal.GetComponent<PortalLogic>(), _context.transform.position);
            Vector3 localPosLast = PortalLogic.InverseTransformPointStabilized(fromPortal.GetComponent<PortalLogic>(), _lastPosition);

            float currentPlayerDot = localPosNow.z;
            float lastPlayerDot = localPosLast.z;
            
            bool crossedPlane = (currentPlayerDot < 0.0f && lastPlayerDot >= 0.0f);
            
            Vector3 positionDelta = _context.transform.position - _lastPosition;
            Vector3 localDelta = PortalLogic.InverseTransformDirectionStabilized(fromPortal.GetComponent<PortalLogic>(), positionDelta);
            bool movingThroughPortal = localDelta.z < -0.001f;
            
            bool clearCrossing = (currentPlayerDot < -0.02f && lastPlayerDot >= 0.0f);
            
            if (crossedPlane && (movingThroughPortal || clearCrossing))
            {
                Debug.Log($"[PLAYER_PORTAL_STAY_CROSSING] Crossing detected! currentDot: {currentPlayerDot:F3}, lastDot: {lastPlayerDot:F3}");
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

    /// <summary>
    /// Checks if the player is currently within the active portal zone.
    /// </summary>
    /// <returns>True if the player is on a portal surface.</returns>
    public bool IsOnPortalSurface()
    {
        if (!_isInPortalZone) return false;

        if (!IsValidPortal(_currentFromPortal) || !IsValidPortal(_currentToPortal))
        {
            ForceResetPortalState();
            return false;
        }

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
    /// Checks if the specified portal is the current source portal.
    /// </summary>
    /// <param name="portal">The portal to check.</param>
    /// <returns>True if the specified portal matches the current source portal.</returns>
    public bool IsCurrentFromPortal(GameObject portal)
    {
        if (!_isInPortalZone) return false;
        if (portal == null) return false;
        if (_currentFromPortalId < 0) return false;
        
        try
        {
            return portal.GetInstanceID() == _currentFromPortalId;
        }
        catch (System.Exception)
        {
            return false;
        }
    }
    
    /// <summary>
    /// Checks if the specified portal is the current target portal.
    /// </summary>
    /// <param name="portal">The portal to check.</param>
    /// <returns>True if the specified portal matches the current destination portal.</returns>
    public bool IsCurrentToPortal(GameObject portal)
    {
        if (!_isInPortalZone) return false;
        if (portal == null) return false;
        if (_currentToPortalId < 0) return false;
        
        try
        {
            return portal.GetInstanceID() == _currentToPortalId;
        }
        catch (System.Exception)
        {
            return false;
        }
    }

    /// <summary>
    /// Validates currently tracked portal links and resets state if they are lost.
    /// </summary>
    private void ValidatePortalLinks()
    {
        if (!_isInPortalZone) return;

        bool fromValid = IsValidPortal(_currentFromPortal);
        bool toValid = IsValidPortal(_currentToPortal);

        if (!fromValid || !toValid)
        {
            Debug.LogWarning($"[PLAYER_TELEPORT] Lost portal link in ValidatePortalLinks. fromValid: {fromValid}, toValid: {toValid}. Forcing reset.");
            ForceResetPortalState();
        }
    }
    
    /// <summary>
    /// Initiates the teleportation process between two portals.
    /// </summary>
    /// <param name="fromPortal">The source portal.</param>
    /// <param name="toPortal">The destination portal.</param>
    private void PerformTeleport(GameObject fromPortal, GameObject toPortal)
    {
        Debug.Log($"[PLAYER_TELEPORT_PERFORM] Starting PerformTeleport - From: {fromPortal?.name ?? "NULL"}, To: {toPortal?.name ?? "NULL"}");
        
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

        Debug.Log($"[PLAYER_TELEPORT_PERFORM] Portals valid, proceeding with Teleport...");
        Teleport(fromPortal, toPortal);
        
        Managers.Player.SoundCommunicator?.PlayWarpSound();

        _teleportCooldownTime = Time.time + TELEPORT_COOLDOWN;
        _lastPosition = _context.transform.position;
        Debug.Log($"[PLAYER_TELEPORT_PERFORM] Teleport complete. Calling OnPortalEnter with swapped portals: {toPortal.name} -> {fromPortal.name}");
        OnPortalEnter(toPortal, fromPortal);
    }

    /// <summary>
    /// Inner core of the teleport logic: handles position, rotation, camera pitch, and velocity transformation.
    /// </summary>
    /// <param name="fromPortal">The source portal.</param>
    /// <param name="toPortal">The destination portal.</param>
    private void Teleport(GameObject fromPortal, GameObject toPortal)
    {
        Debug.Log($"[PLAYER_TELEPORT_INNERMOST] Teleport() started - From: {fromPortal?.name}, To: {toPortal?.name}");
        
        if (!IsValidPortal(fromPortal) || !IsValidPortal(toPortal))
        {
            Debug.LogWarning("[PlayerTeleportStrategy.Teleport] One or both portals are not valid!");
            ForceResetPortalState();
            return;
        }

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

        PortalLogic srcLogic = fromPortal.GetComponent<PortalLogic>();
        PortalLogic dstLogic = toPortal.GetComponent<PortalLogic>();
        Quaternion srcRot = srcLogic.GetStabilizedRotation();
        Quaternion dstRot = dstLogic.GetStabilizedRotation();
        Quaternion portalDelta = dstRot * Quaternion.Euler(0, 180, 0) * Quaternion.Inverse(srcRot);

        bool isInfiniteFall = (IsFloorPortal(fromPortal.transform) && IsCeilingPortal(toPortal.transform)) ||
                               (IsCeilingPortal(fromPortal.transform) && IsFloorPortal(toPortal.transform));

        Vector3 localPos = PortalLogic.InverseTransformPointStabilized(srcLogic, _context.transform.position);

        const float defaultExitOffset = 0.30f;
        float exitOffset = defaultExitOffset;

        float timeDelta = Time.time - _lastTeleportTime;
        if (timeDelta < 0.05f)
            _rapidTeleportCount++;
        else
            _rapidTeleportCount = 0;

        if (isInfiniteFall)
            exitOffset = 0.40f;
        else if (_rapidTeleportCount > 2)
            exitOffset = 0.35f;
        _lastTeleportTime = Time.time;

        Vector3 targetPosition = new Vector3(-localPos.x, localPos.y, exitOffset);
        targetPosition = PortalLogic.TransformPointStabilized(dstLogic, targetPosition);
        _context.transform.position = targetPosition;

        if (srcLogic != null)
        {
            Collider playerCollider = _context.GetComponent<Collider>();
            if (playerCollider != null)
            {
                srcLogic.RestoreCollisionForObject(playerCollider);
            }
        }

        if (cameraTransform != null)
        {
            Quaternion desiredCameraWorldRot = portalDelta * cameraWorldRotation;

            Vector3 desiredForward = desiredCameraWorldRot * Vector3.forward;
            Vector3 flatForward = Vector3.ProjectOnPlane(desiredForward, Vector3.up);

            float bodyYaw;
            if (flatForward.sqrMagnitude > 1e-4f)
            {
                flatForward.Normalize();
                bodyYaw = Mathf.Atan2(flatForward.x, flatForward.z) * Mathf.Rad2Deg;
            }
            else
            {
                Vector3 bodyFwdThruPortal = portalDelta * _context.transform.forward;
                Vector3 flatBodyFwd = Vector3.ProjectOnPlane(bodyFwdThruPortal, Vector3.up);
                if (flatBodyFwd.sqrMagnitude > 1e-4f)
                {
                    flatBodyFwd.Normalize();
                    bodyYaw = Mathf.Atan2(flatBodyFwd.x, flatBodyFwd.z) * Mathf.Rad2Deg;
                }
                else
                {
                    bodyYaw = _context.transform.eulerAngles.y;
                }
            }

            Quaternion bodyRot = Quaternion.Euler(0, bodyYaw, 0);
            _context.transform.rotation = bodyRot;
            Physics.SyncTransforms();

            float pitch = Mathf.Asin(Mathf.Clamp(-desiredForward.y, -1f, 1f)) * Mathf.Rad2Deg;
            pitch = Mathf.Clamp(pitch, -90f, 90f);

            Vector3 desiredUp = desiredCameraWorldRot * Vector3.up;
            bool isUpsideDown = Vector3.Dot(desiredUp, Vector3.up) < 0f;

            Debug.Log($"[TELEPORT_ROT] desiredForward={desiredForward}, desiredUp={desiredUp}, pitch={pitch:F1}, isUpsideDown={isUpsideDown}, isInfiniteFall={isInfiniteFall}");

            if (isUpsideDown && !isInfiniteFall)
            {
                ApplyCameraPitch(cameraTransform, cameraMouseLook, pitch);

                float correctedPitch = Mathf.Clamp(-pitch, -90f, 90f);
                Debug.Log($"[TELEPORT_ROT] Upside-down lerp: rawPitch={pitch:F1} → correctedPitch={correctedPitch:F1}");
                StartCameraPitchLerp(cameraTransform, cameraMouseLook, correctedPitch, FLOOR_CAMERA_LERP_TIME);
            }
            else
            {
                ApplyCameraPitch(cameraTransform, cameraMouseLook, pitch);
            }
        }
        else
        {
            Quaternion desiredBodyRot = portalDelta * _context.transform.rotation;
            float yaw = NormalizeAngle(desiredBodyRot.eulerAngles.y);
            _context.transform.rotation = Quaternion.Euler(0, yaw, 0);
            Physics.SyncTransforms();
        }

        Vector3 newVelocity = TransformDirectionAcrossPortals(
            fromPortal.GetComponent<PortalLogic>(),
            toPortal.GetComponent<PortalLogic>(),
            _oldLinearVelocity);

        float entrySpeed = _oldLinearVelocity.magnitude;
        float targetSpeed = entrySpeed;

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

        if (input != null)
        {
            GameObject heldObject = input.GetHeldObject();
            
            if (heldObject != null)
            {
                input.OnPlayerTeleportedWithHeldObject(toPortal);
            }
            
            if (BackPhantom.HasHeldObject())
            {
                input.EndPortalHold();
                BackPhantom.ClearHeldObject();
            }
        }
    }

    /// <summary>
    /// Updates the visual phantom used for cross-portal rendering.
    /// </summary>
    /// <param name="fromPortal">The portal being entered.</param>
    /// <param name="toPortal">The target portal.</param>
    private void UpdatePhantom(GameObject fromPortal, GameObject toPortal)
    {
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

            if (_phantom == null) return; 

            CalculatePhantomTransform(fromPortal, toPortal, _context.transform, out Vector3 targetPos, out Quaternion newRotation);

            _phantom.transform.SetPositionAndRotation(targetPos, newRotation);
            
            SyncPhantomAnimations();
        }
        catch (System.Exception ex)
        {
            Debug.LogWarning($"[PLAYER_TELEPORT] Exception in UpdatePhantom: {ex.Message}");
        }
    }

    /// <summary>
    /// Synchronizes the player's animations to the phantom object.
    /// </summary>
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

    /// <summary>
    /// Calculates the correct world position and rotation for the phantom object relative to the destination portal.
    /// </summary>
    /// <param name="fromPortal">The source portal.</param>
    /// <param name="toPortal">The target portal.</param>
    /// <param name="original">The original player transform.</param>
    /// <param name="position">Output world position.</param>
    /// <param name="rotation">Output world rotation.</param>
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
            Vector3 localPos = PortalLogic.InverseTransformPointStabilized(fromPortal.GetComponent<PortalLogic>(), original.position);
            
            Vector3 targetLocalPos = new Vector3(-localPos.x, localPos.y, -localPos.z);
            position = PortalLogic.TransformPointStabilized(toPortal.GetComponent<PortalLogic>(), targetLocalPos);

            Quaternion src = fromPortal.GetComponent<PortalLogic>().GetStabilizedRotation();
            Quaternion dst = toPortal.GetComponent<PortalLogic>().GetStabilizedRotation();
            Quaternion halfTurn = Quaternion.Euler(0, 180, 0); 
            
            Quaternion delta = dst * halfTurn * Quaternion.Inverse(src);
            
            rotation = delta * original.rotation;
        }
        catch (System.Exception) { }
    }

    /// <summary>
    /// Creates the phantom GameObject as a stripped-down copy of the player.
    /// </summary>
    /// <param name="fromPortal">The source portal.</param>
    /// <param name="toPortal">The target portal.</param>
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

        MonoBehaviour[] scripts = _phantom.GetComponentsInChildren<MonoBehaviour>();
        foreach (var script in scripts)
        {
            Object.Destroy(script);
        }

        Rigidbody[] rbs = _phantom.GetComponentsInChildren<Rigidbody>();
        foreach (var rb in rbs) Object.Destroy(rb);

        Collider[] cols = _phantom.GetComponentsInChildren<Collider>();
        foreach (var col in cols) Object.Destroy(col);

        CharacterController[] ccs = _phantom.GetComponentsInChildren<CharacterController>();
        foreach (var cc in ccs) Object.Destroy(cc);

        AudioListener[] als = _phantom.GetComponentsInChildren<AudioListener>();
        foreach (var al in als) Object.Destroy(al);
        
        AudioSource[] ass = _phantom.GetComponentsInChildren<AudioSource>();
        foreach (var audioSource in ass) Object.Destroy(audioSource);

        Camera[] cams = _phantom.GetComponentsInChildren<Camera>();
        foreach (var cam in cams) Object.Destroy(cam);
    }

    /// <summary>
    /// Transforms a direction vector from one portal's basis to another.
    /// </summary>
    /// <param name="fromPortal">The source portal.</param>
    /// <param name="toPortal">The target portal.</param>
    /// <param name="direction">The world-space direction vector.</param>
    /// <returns>The transformed world-space direction vector.</returns>
    private static Vector3 TransformDirectionAcrossPortals(PortalLogic fromPortal, PortalLogic toPortal, Vector3 direction)
    {
        Vector3 localDir = PortalLogic.InverseTransformDirectionStabilized(fromPortal, direction);
        localDir = new Vector3(-localDir.x, localDir.y, -localDir.z);
        return PortalLogic.TransformDirectionStabilized(toPortal, localDir);
    }

    /// <summary>
    /// Checks if the given portal transform is oriented as a floor portal.
    /// </summary>
    /// <param name="portalTransform">The transform of the portal.</param>
    /// <returns>True if the portal is facing upward.</returns>
    private static bool IsFloorPortal(Transform portalTransform)
    {
        float upDot = Vector3.Dot(portalTransform.forward, Vector3.up);
        return upDot > FLOOR_PORTAL_DOT_THRESHOLD;
    }
    
    /// <summary>
    /// Checks if the given portal transform is oriented as a ceiling portal.
    /// </summary>
    /// <param name="portalTransform">The transform of the portal.</param>
    /// <returns>True if the portal is facing downward.</returns>
    private static bool IsCeilingPortal(Transform portalTransform)
    {
        float upDot = Vector3.Dot(portalTransform.forward, Vector3.up);
        return upDot < -FLOOR_PORTAL_DOT_THRESHOLD;
    }

    /// <summary>
    /// Checks if the given portal transform is oriented as a wall portal.
    /// </summary>
    /// <param name="portalTransform">The transform of the portal.</param>
    /// <returns>True if the portal is facing horizontally.</returns>
    private static bool IsWallPortal(Transform portalTransform)
    {
        float upDot = Mathf.Abs(Vector3.Dot(portalTransform.forward, Vector3.up));
        return upDot <= FLOOR_PORTAL_DOT_THRESHOLD;
    }

    /// <summary>
    /// Determines whether the camera should lerp to a flat pitch based on the destination portal.
    /// </summary>
    /// <param name="srcPortal">The source portal transform.</param>
    /// <param name="destPortal">The destination portal transform.</param>
    /// <returns>True if the destination is a floor portal.</returns>
    private bool ShouldLerpToFloor(Transform srcPortal, Transform destPortal)
    {
        float dot = Vector3.Dot(destPortal.forward, Vector3.up);
        bool result = dot > FLOOR_PORTAL_DOT_THRESHOLD;
        return result;
    }

    /// <summary>
    /// Starts a coroutine to smoothly interpolate the camera's pitch.
    /// </summary>
    /// <param name="cameraTransform">The camera transform.</param>
    /// <param name="cameraMouseLook">The MouseLook controller.</param>
    /// <param name="targetPitch">The target pitch angle.</param>
    /// <param name="duration">The time duration of the lerp.</param>
    private void StartCameraPitchLerp(Transform cameraTransform, MouseLook cameraMouseLook, float targetPitch, float duration)
    {
        if (_cameraLerpRoutine != null)
        {
            _context.StopCoroutine(_cameraLerpRoutine);
            _cameraLerpRoutine = null;
        }

        _cameraLerpRoutine = _context.StartCoroutine(LerpCameraPitch(cameraTransform, cameraMouseLook, targetPitch, duration));
    }

    /// <summary>
    /// Coroutine that interpolates the camera pitch over time.
    /// </summary>
    /// <param name="cameraTransform">The camera transform to rotate.</param>
    /// <param name="cameraMouseLook">The MouseLook controller to update.</param>
    /// <param name="targetPitch">The target pitch to reach.</param>
    /// <param name="duration">How long the interpolation should take.</param>
    /// <returns>An IEnumerator for the coroutine.</returns>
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

    /// <summary>
    /// Applies the specified pitch to the camera and its controller.
    /// </summary>
    /// <param name="cameraTransform">The camera transform.</param>
    /// <param name="cameraMouseLook">The MouseLook component.</param>
    /// <param name="pitch">The pitch angle to apply.</param>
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
    /// <summary>
    /// Normalizes an angle to the [-180, 180] range.
    /// </summary>
    /// <param name="angle">The raw angle in degrees.</param>
    /// <returns>The normalized angle in degrees.</returns>
    private static float NormalizeAngle(float angle)
    {
        return Mathf.DeltaAngle(0f, angle);
    }

    /// <summary>
    /// Sets the layer of a GameObject and all its children.
    /// </summary>
    /// <param name="obj">The root GameObject.</param>
    /// <param name="newLayer">The layer index to set.</param>
    private void SetLayerRecursively(GameObject obj, int newLayer)
    {
        obj.layer = newLayer;
        foreach (Transform child in obj.transform)
        {
            SetLayerRecursively(child.gameObject, newLayer);
        }
    }

}

using UnityEngine;

public class PropTeleportStrategy : ITeleportStrategy
{
    private readonly TeleportableObject _context;
    
    // Track last position to detect portal plane crossing
    private Vector3 _lastPosition;

    // Physics sync tracking
    private Vector3 _lastOrigPos;
    private Vector3 _lastClonePos;
    private Vector3 _lastOrigVelocity;
    private Vector3 _lastCloneVelocity;
    
    // Clone spawn timing
    private float _cloneSpawnTime;
    private const float CLONE_PHYSICS_DELAY = 0.05f;

    // Portal references for FixedUpdate
    private GameObject _currentFromPortal;
    private GameObject _currentToPortal;
    private bool _isInPortalZone;
    private bool _isHeld;

    // Safety tracking for portal movement/destruction
    private Vector3 _lastFromPortalPos;
    private Quaternion _lastFromPortalRot;

    // Portal replacement tracking
    private string _currentPortalColor;
    private Vector3 _lastLocalPos;
    private Quaternion _lastLocalRot;

    // Threshold for detecting significant movement
    private const float MOVEMENT_THRESHOLD = 0.001f;
    private const float VELOCITY_SYNC_STRENGTH = 0.8f;
    private const float FLOOR_PORTAL_DOT_THRESHOLD = 0.85f;
    private const float MIN_FLOOR_EXIT_SPEED = 3.0f;
    private const float PLANE_CROSSING_THRESHOLD = 0.0f;
    private const float MOVEMENT_THROUGH_PORTAL_THRESHOLD = -0.0001f;
    private const float CLEAR_CROSSING_THRESHOLD = -0.02f;
    private const float VELOCITY_DIVERGENCE_THRESHOLD = 0.5f;
    private const float VELOCITY_MAGNITUDE_DELTA = 0.1f;
    private const float RESTING_ERROR_THRESHOLD = 0.02f;
    private const float RESTING_ROTATION_THRESHOLD = 1.0f;
    private const float RESTING_VELOCITY_THRESHOLD = 0.1f;
    private const float RESTING_ANGULAR_VELOCITY_THRESHOLD = 0.1f;

    private static Quaternion CalculateRotationThroughPortal(PortalLogic fromPortal, PortalLogic toPortal, Quaternion originalRotation)
    {
        // Use Stabilized rotation calculation to avoid shear
        Quaternion halfTurn = Quaternion.Euler(0, 180, 0);
        Quaternion src = fromPortal.GetStabilizedRotation();
        Quaternion dst = toPortal.GetStabilizedRotation();
        
        Quaternion relativeRot = Quaternion.Inverse(src) * originalRotation;
        return dst * halfTurn * relativeRot;
    }

    public PropTeleportStrategy(TeleportableObject context)
    {
        _context = context;
        _lastPosition = context.transform.position;
    }

    public void FixedUpdate()
    {
        if (!_isInPortalZone) return;

        // === FIX: Validazione portali nel FixedUpdate ===
        // Se uno dei portali è stato distrutto/disabilitato, pulisci lo stato
        if (_currentFromPortal != null && !_currentFromPortal.activeInHierarchy)
        {
            Debug.LogWarning("[PropTeleportStrategy] Portale di partenza distrutto durante FixedUpdate. Esco dalla zona.");
            OnPortalExit();
            return;
        }

        if (_currentToPortal != null && !_currentToPortal.activeInHierarchy)
        {
            Debug.LogWarning("[PropTeleportStrategy] Portale di destinazione distrutto durante FixedUpdate. Esco dalla zona.");
            OnPortalExit();
            return;
        }

        // Update Local Tracking if portal exists
        if (_currentFromPortal != null)
        {
            PortalLogic pl = _currentFromPortal.GetComponent<PortalLogic>();
            if (pl != null)
            {
                _lastLocalPos = PortalLogic.InverseTransformPointStabilized(pl, _context.transform.position);
                _lastLocalRot = Quaternion.Inverse(pl.GetStabilizedRotation()) * _context.transform.rotation;
            }
        }

        // Check for Portal Destruction / Replacement
        if (_currentFromPortal == null)
        {
            // Attempt to find replacement portal
            GameObject newPortal = null;
            if (!string.IsNullOrEmpty(_currentPortalColor))
            {
                newPortal = Managers.Portal.GetPortal(_currentPortalColor);
            }

            if (newPortal != null && newPortal != _currentFromPortal)
            {
                // Portal Replaced! Snap object to new portal
                _currentFromPortal = newPortal;
                _lastFromPortalPos = newPortal.transform.position; 
                _lastFromPortalRot = newPortal.transform.rotation;
                
                // Snap Position using Stabilized Math
                PortalLogic newPl = newPortal.GetComponent<PortalLogic>();
                Vector3 newWorldPos = PortalLogic.TransformPointStabilized(newPl, _lastLocalPos);
                Quaternion newWorldRot = newPl.GetStabilizedRotation() * _lastLocalRot;

                Rigidbody rb = _context.gameObject.GetComponent<Rigidbody>();
                if (rb != null && !rb.isKinematic)
                {
                    rb.MovePosition(newWorldPos);
                    rb.MoveRotation(newWorldRot);
                }
                else
                {
                    _context.transform.SetPositionAndRotation(newWorldPos, newWorldRot);
                }

                // Try to recover link to destination portal (likely other color)
                string otherColor = (_currentPortalColor == "blue") ? "orange" : "blue";
                _currentToPortal = Managers.Portal.GetPortal(otherColor);
                
                // Continue execution effectively "teleported" to new frame
            }
            else
            {
                // Truly destroyed or no replacement found
                ForceResetPortalState();
                return;
            }
        }
        else if (_currentToPortal == null)
        {
             // Destination destroyed? Try to refresh it.
             string otherColor = (_currentPortalColor == "blue") ? "orange" : "blue";
             _currentToPortal = Managers.Portal.GetPortal(otherColor);
             
             // If still null, that's fine, we can't teleport but we don't need to destroy the object 
             // UNLESS traversal relies on it. But traversal relies on "CompleteTeleport".
             // If dest is missing, we just haven't teleported yet.
             // However, SyncPhysics MIGHT need it.
        }

        if (_currentFromPortal == null) // Double check safety
        {
            ForceResetPortalState();
            return;
        }
        
        // Handle Portal Movement
        Vector3 portalPosDelta = _currentFromPortal.transform.position - _lastFromPortalPos;
        if (portalPosDelta.sqrMagnitude > 1e-6f)
        {
             // Move the object along with the portal to keep it "inside" (relative to portal)
             // We use Transform directly or Rigidbody.MovePosition. 
             // Since it's a Prop with Rigidbody, MovePosition is safer for physics, 
             // but direct transform is friendlier for "sticking" in this specific edge case.
             // Given we are simulating being "parented", adding to transform is acceptable here.
             _context.transform.position += portalPosDelta;
             
             // Also move the clone to keep visual sync (although SyncPhysics will handle it, being explicit helps)
             if (_context.Clone != null)
             {
                 // Clone should move relative to its portal? 
                 // Actually, if we move the original, SyncPhysics will see the original moved and drag the clone.
                 // But wait, if the FROM portal moves, the Original should move with it.
                 // If the TO portal moves, the Clone should move with it? 
                 // The current request implies "if I move the portal... the object is maintained inside".
                 // Usually this means the FROM portal moving drags the object.
             }
        }

        // Update portal tracking
        _lastFromPortalPos = _currentFromPortal.transform.position;
        _lastFromPortalRot = _currentFromPortal.transform.rotation;

        if (_context.Clone == null) return;
        if (_isHeld) return; // Let held object logic handle this

        SynchronizePhysics(_currentFromPortal, _currentToPortal);
    }

    public void LateUpdate()
    {
        // Track position for crossing detection
        _lastPosition = _context.transform.position;

        // Visual Sync for Kinematic Clone (Early Frames)
        if (_context.Clone != null && _isInPortalZone && _currentFromPortal != null && _currentToPortal != null)
        {
            Rigidbody cloneRb = _context.Clone.GetComponent<Rigidbody>();
            if (cloneRb != null && cloneRb.isKinematic)
            {
                SetClonePositionAndRotation(_currentFromPortal, _currentToPortal);
            }
        }
    }

    public void OnPortalEnter(GameObject fromPortal, GameObject toPortal)
    {
        Debug.Log($"[PROP_TELEPORT] OnPortalEnter - Object: {_context.gameObject.name}, From: {fromPortal?.name}, To: {toPortal?.name}");
        if (toPortal != null && _context.Clone == null)
        {
            // Skip if this is already a clone
            if (_context.gameObject.name.EndsWith("_")) 
            {
                Debug.Log($"[PROP_TELEPORT] Skipping - this is already a clone: {_context.gameObject.name}");
                return;
            }
            
            Debug.Log($"[PROP_TELEPORT] Creating clone for {_context.gameObject.name}");
            CreateClone(fromPortal, toPortal);
            SetClonePositionAndRotation(fromPortal, toPortal);
            
            // Store portal references
            _currentFromPortal = fromPortal;
            _currentToPortal = toPortal;
            
            // Disable collision between clone and destination wall
            // The clone spawns behind the destination portal and may not trigger OnTriggerEnter
            PortalLogic toPortalLogic = toPortal.GetComponent<PortalLogic>();
            if (toPortalLogic != null && _context.Clone != null)
            {
                Collider cloneCollider = _context.Clone.GetComponent<Collider>();
                if (cloneCollider != null)
                {
                    // Use RegisterClone to ensure consistent state and prevent double counting
                    // This handles tracking and collision disabling in one go
                    toPortalLogic.RegisterClone(cloneCollider);
                    Debug.Log($"[PROP_TELEPORT] Registered clone override with dest wall");
                }
            }
            _isInPortalZone = true;

            // Initialize safety tracking
            _lastFromPortalPos = fromPortal.transform.position;
            _lastFromPortalRot = fromPortal.transform.rotation;

            // Identify Portal Color
            GameObject bluePortal = Managers.Portal.GetPortal("blue");
            GameObject orangePortal = Managers.Portal.GetPortal("orange");
            
            if (fromPortal == bluePortal) _currentPortalColor = "blue";
            else if (fromPortal == orangePortal) _currentPortalColor = "orange";
            else _currentPortalColor = null;

            // Initialize Local Tracking
            PortalLogic pl = fromPortal.GetComponent<PortalLogic>();
            _lastLocalPos = PortalLogic.InverseTransformPointStabilized(pl, _context.transform.position);
            _lastLocalRot = Quaternion.Inverse(pl.GetStabilizedRotation()) * _context.transform.rotation;
            
            Debug.Log($"[PROP_TELEPORT] OnPortalEnter complete for {_context.gameObject.name}");
        }
    }

    public void OnPortalStay(GameObject fromPortal, GameObject toPortal)
    {
        // Skip if this is already a clone
        if (_context.gameObject.name.EndsWith("_")) return;
        
        // === FIX: Validazione che il portale di destinazione sia ancora valido ===
        // Se toPortal è stato distrutto/disabilitato, interrompi
        if (toPortal == null || !toPortal.activeInHierarchy)
        {
            Debug.LogWarning("[PropTeleportStrategy] Portale di destinazione non valido in OnPortalStay. Esco dalla zona.");
            OnPortalExit();
            return;
        }
        
        // Cooldown check
        if (Time.time < _context.GetNextTeleportTime()) return;

        // NOTE: Wall collision is now managed by PortalLogic's OnTriggerEnter/Exit
        // with reference counting - no need to manually disable here

        // Check if held by player - improved detection
        _isHeld = _context.isHeld;  // Primary check: TeleportableObject flag
        
        // Secondary check: FPSInput reference
        if (!_isHeld)
        {
            GameObject player = GameObject.Find("Player");
            if (player != null)
            {
                FPSInput fpsInput = player.GetComponent<FPSInput>();
                if (fpsInput != null && fpsInput.GetHeldObject() == _context.gameObject)
                {
                    _isHeld = true;
                }
            }
        }
        
        // Fallback: parent check (legacy)
        if (!_isHeld)
        {
            GameObject root = GetRootParent(_context.gameObject.transform);
            _isHeld = root.name == "Player";
        }

        // Create clone if not exists
        if (_context.Clone == null)
        {
            CreateClone(fromPortal, toPortal);
        }

        // Update portal references
        _currentFromPortal = fromPortal;
        _currentToPortal = toPortal;
        _isInPortalZone = true;

        // Always update clone position while in portal (for held objects)
        if (_context.Clone != null && _isHeld)
        {
            UpdateClonePositionForHeld(fromPortal, toPortal);
        }

        // Calculate crossing detection using Surface
        // Calculate crossing detection using Stabilized Math (Orthogonal Plane)
        Vector3 localPosNow = PortalLogic.InverseTransformPointStabilized(fromPortal.GetComponent<PortalLogic>(), _context.transform.position);
        Vector3 localPosLast = PortalLogic.InverseTransformPointStabilized(fromPortal.GetComponent<PortalLogic>(), _lastPosition);

        float currentDot = localPosNow.z;
        float lastDot = localPosLast.z;

        // Crossing detection logic (matching PlayerTeleportStrategy for consistency)
        bool crossedPlane = (currentDot < PLANE_CROSSING_THRESHOLD && lastDot >= PLANE_CROSSING_THRESHOLD);
        
        // Use POSITION DELTA to ensure we are actually moving THROUGH the portal
        Vector3 positionDelta = _context.transform.position - _lastPosition;
        Vector3 localDelta = PortalLogic.InverseTransformDirectionStabilized(fromPortal.GetComponent<PortalLogic>(), positionDelta);
        bool movingThroughPortal = localDelta.z < MOVEMENT_THROUGH_PORTAL_THRESHOLD;
        
        // Clear crossing: Allows teleport if we've significantly crossed the plane, 
        // even if delta is tiny (helps with resting objects when portal is placed)
        bool clearCrossing = (currentDot < CLEAR_CROSSING_THRESHOLD && lastDot >= PLANE_CROSSING_THRESHOLD);

        // Teleport when crossing the portal plane 
        if (crossedPlane && (movingThroughPortal || clearCrossing))
        {
            // === FIX: Validazione portali prima di teleportare ===
            // Se uno dei portali non è più valido, annulla il teleporto
            if (!fromPortal.activeInHierarchy || !toPortal.activeInHierarchy)
            {
                Debug.LogWarning("[PropTeleportStrategy] Tentativo di teleportare attraverso portale non valido. Annullo.");
                OnPortalExit();
                return;
            }

            Debug.Log($"[PROP_TELEPORT] Crossing detected! currentDot: {currentDot:F3}, lastDot: {lastDot:F3}, moving: {movingThroughPortal}, clear: {clearCrossing}");
            CompleteTeleport(fromPortal, toPortal, _context.isHeld);
        }
    }

    public void OnPortalExit()
    {
        Debug.Log($"[PROP_TELEPORT] OnPortalExit - Object: {_context.gameObject.name}, HasClone: {_context.Clone != null}");
        // Check if exit is due to portal destruction
        if (_isInPortalZone)
        {
            if (_currentFromPortal == null || _currentToPortal == null)
            {
                ForceResetPortalState();
                return;
            }
        }

        _isInPortalZone = false;
        _currentFromPortal = null;
        _currentToPortal = null;

        // Destroy clone when exiting portal without teleporting
        if (_context.Clone != null)
        {
            Debug.Log($"[PROP_TELEPORT] Destroying clone: {_context.Clone.name}");
            Object.Destroy(_context.Clone);
            _context.Clone = null;
        }
        Debug.Log($"[PROP_TELEPORT] OnPortalExit complete");
    }

    private void SynchronizePhysics(GameObject fromPortal, GameObject toPortal)
    {
        if (_context.Clone == null) return;

        Rigidbody origRb = _context.gameObject.GetComponent<Rigidbody>();
        Rigidbody cloneRb = _context.Clone.GetComponent<Rigidbody>();

        if (origRb == null || cloneRb == null) return;

        // --- 0. Visual / Physics Transition Check ---
        if (cloneRb.isKinematic)
        {
            if (Time.time - _cloneSpawnTime > CLONE_PHYSICS_DELAY)
            {
                cloneRb.isKinematic = false;
                
                // Initial Velocity Sync
                cloneRb.linearVelocity = TransformDirectionAcrossPortals(
                    fromPortal.GetComponent<PortalLogic>(),
                    toPortal.GetComponent<PortalLogic>(),
                    origRb.linearVelocity);
                cloneRb.angularVelocity = TransformDirectionAcrossPortals(
                    fromPortal.GetComponent<PortalLogic>(),
                    toPortal.GetComponent<PortalLogic>(),
                    origRb.angularVelocity);
            }
            else
            {
                return; // Still in visual-only mode
            }
        }

        // --- 1. Resting Deadzone check ---
        // Calculate where the clone *should* be
        PortalLogic fromLogic = fromPortal.GetComponent<PortalLogic>();
        PortalLogic toLogic = toPortal.GetComponent<PortalLogic>();
        
        Vector3 localPos = PortalLogic.InverseTransformPointStabilized(fromLogic, _context.transform.position);
        Vector3 mirroredLocalPos = new Vector3(-localPos.x, localPos.y, -localPos.z);
        Vector3 targetClonePos = PortalLogic.TransformPointStabilized(toLogic, mirroredLocalPos);
        Quaternion targetCloneRot = CalculateRotationThroughPortal(fromLogic, toLogic, _context.transform.rotation);

        float positionError = Vector3.Distance(cloneRb.position, targetClonePos);
        float rotationError = Quaternion.Angle(cloneRb.rotation, targetCloneRot);

        // If error is tiny AND both objects are relatively slow, do nothing.
        // This prevents micro-jitter when resting on the floor.
        if (positionError < RESTING_ERROR_THRESHOLD &&
            rotationError < RESTING_ROTATION_THRESHOLD &&
            origRb.linearVelocity.magnitude < RESTING_VELOCITY_THRESHOLD &&
            cloneRb.linearVelocity.magnitude < RESTING_VELOCITY_THRESHOLD &&
            origRb.angularVelocity.magnitude < RESTING_ANGULAR_VELOCITY_THRESHOLD &&
            cloneRb.angularVelocity.magnitude < RESTING_ANGULAR_VELOCITY_THRESHOLD)
        {
            return;
        }

        // --- 2. Authority Check via Collision Detection ---
        // Clone is master if it was pushed this frame (detected by CloneCollisionRelay)
        CloneCollisionRelay relay = _context.Clone.GetComponent<CloneCollisionRelay>();
        bool cloneIsMaster = relay != null && relay.WasPushedThisFrame;

        // Fallback: Velocity-based authority (clone accelerating independently)
        if (!cloneIsMaster)
        {
            Vector3 expectedCloneVel = TransformDirectionAcrossPortals(
                fromPortal.GetComponent<PortalLogic>(),
                toPortal.GetComponent<PortalLogic>(),
                origRb.linearVelocity);
            float velocityError = (cloneRb.linearVelocity - expectedCloneVel).magnitude;
            // Clone is master if its velocity diverges significantly from expected
            cloneIsMaster = velocityError > VELOCITY_DIVERGENCE_THRESHOLD && cloneRb.linearVelocity.magnitude > origRb.linearVelocity.magnitude + VELOCITY_MAGNITUDE_DELTA;
        }

        if (cloneIsMaster)
        {
            // Sync Clone (Master) -> Original (Slave)
            SyncHard(fromPortal, toPortal, 
                _context.Clone.transform, cloneRb, 
                _context.transform, origRb, 
                true);
        }
        else
        {
            // Sync Original (Master) -> Clone (Slave)
            SyncHard(fromPortal, toPortal,
                _context.transform, origRb, 
                _context.Clone.transform, cloneRb, 
                false);
        }

        // --- 3. Update Tracking ---
        _lastOrigPos = _context.transform.position;
        _lastClonePos = _context.Clone.transform.position;
        _lastOrigVelocity = origRb.linearVelocity;
        _lastCloneVelocity = cloneRb.linearVelocity;
    }

    private void SyncHard(
        GameObject fromPortal, GameObject toPortal,
        Transform masterT, Rigidbody masterRb,
        Transform slaveT, Rigidbody slaveRb,
        bool isCloneToOrig)
    {
        // Calculate Slave Target Position
        // If syncing Orig->Clone: Master is relative to 'fromPortal', Target is relative to 'toPortal'
        // If syncing Clone->Orig: Master is relative to 'toPortal', Target is relative to 'fromPortal'
        
        Transform masterPortalTransform = isCloneToOrig ? toPortal.transform : fromPortal.transform;
        Transform slavePortalTransform = isCloneToOrig ? fromPortal.transform : toPortal.transform;
        
        PortalLogic masterLogic = masterPortalTransform.GetComponent<PortalLogic>();
        PortalLogic slaveLogic = slavePortalTransform.GetComponent<PortalLogic>();

        Vector3 localPos = PortalLogic.InverseTransformPointStabilized(masterLogic, masterT.position);
        Vector3 mirroredLocalPos = new Vector3(-localPos.x, localPos.y, -localPos.z);
        Vector3 targetSlavePos = PortalLogic.TransformPointStabilized(slaveLogic, mirroredLocalPos);

        // Calculate Slave Target Rotation using the correct formula
        Quaternion targetSlaveRot = CalculateRotationThroughPortal(masterLogic, slaveLogic, masterT.rotation);

        // Apply HARD Sync - Immediate position snap for responsiveness
        // Use transform directly instead of MovePosition to eliminate interpolation delay
        slaveT.position = targetSlavePos;
        slaveT.rotation = targetSlaveRot;

        // Overwrite Velocity - No Blending
        // Slave must strictly match Master's velocity state
        slaveRb.linearVelocity = TransformDirectionAcrossPortals(
            masterLogic,
            slaveLogic,
            masterRb.linearVelocity);
        slaveRb.angularVelocity = TransformDirectionAcrossPortals(
            masterLogic,
            slaveLogic,
            masterRb.angularVelocity);
    }

    private void CalculateCloneTransform(GameObject fromPortal, GameObject toPortal, Transform original, out Vector3 position, out Quaternion rotation)
    {
        PortalLogic fromLogic = fromPortal.GetComponent<PortalLogic>();
        PortalLogic toLogic = toPortal.GetComponent<PortalLogic>();

        // Calculate position relative to source portal
        Vector3 localPos = PortalLogic.InverseTransformPointStabilized(fromLogic, original.position);

        // Mirror X and Z for the destination (same as PlayerTeleportStrategy)
        Vector3 targetLocalPos = new Vector3(-localPos.x, localPos.y, -localPos.z);
        position = PortalLogic.TransformPointStabilized(toLogic, targetLocalPos);

        // Calculate rotation using the corrected formula
        rotation = CalculateRotationThroughPortal(fromLogic, toLogic, original.rotation);
    }

    private void CreateClone(GameObject fromPortal, GameObject toPortal)
    {
        CalculateCloneTransform(fromPortal, toPortal, _context.transform, out Vector3 spawnPos, out Quaternion spawnRot);
        
        _context.Clone = Object.Instantiate(_context.gameObject, spawnPos, spawnRot);
        
        // Add collision relay for authority detection
        if (_context.Clone.GetComponent<CloneCollisionRelay>() == null)
        {
            _context.Clone.AddComponent<CloneCollisionRelay>();
        }
        
        // Ensure original name doesn't have trailing underscore
        if (_context.gameObject.name.EndsWith("_"))
        {
            _context.gameObject.name = _context.gameObject.name.Remove(_context.gameObject.name.Length - 1);
        }
        _context.Clone.name = _context.gameObject.name + "_";

        // Ignore collisions between original and clone
        IgnoreCollisionsBetweenObjects(_context.gameObject, _context.Clone);

        // Initialize tracking variables
        _lastOrigPos = _context.transform.position;
        _lastClonePos = _context.Clone.transform.position;

        Rigidbody origRb = _context.gameObject.GetComponent<Rigidbody>();
        Rigidbody cloneRb = _context.Clone.GetComponent<Rigidbody>();
        
        // Start as Kinematic for visual sync (prevent first-frame desync)
        if (cloneRb != null) 
        {
            cloneRb.isKinematic = true;
            _cloneSpawnTime = Time.time;
        }

        if (origRb != null) _lastOrigVelocity = origRb.linearVelocity;
        if (cloneRb != null) _lastCloneVelocity = cloneRb.linearVelocity;
    }

    private void IgnoreCollisionsBetweenObjects(GameObject obj1, GameObject obj2)
    {
        Collider[] colliders1 = obj1.GetComponentsInChildren<Collider>();
        Collider[] colliders2 = obj2.GetComponentsInChildren<Collider>();

        foreach (Collider c1 in colliders1)
        {
            foreach (Collider c2 in colliders2)
            {
                if (c1 != null && c2 != null)
                {
                    Physics.IgnoreCollision(c1, c2, true);
                }
            }
        }
    }

    private void SetClonePositionAndRotation(GameObject fromPortal, GameObject toPortal)
    {
        if (_context.Clone == null) return;

        CalculateCloneTransform(fromPortal, toPortal, _context.transform, out Vector3 targetPos, out Quaternion newRotation);

        _context.Clone.transform.SetPositionAndRotation(targetPos, newRotation);

        // Sync velocities
        Rigidbody origRb = _context.gameObject.GetComponent<Rigidbody>();
        Rigidbody cloneRb = _context.Clone.GetComponent<Rigidbody>();
        if (origRb != null && cloneRb != null)
        {
            // Only sync velocity if not kinematic (avoid warning)
            if (!cloneRb.isKinematic)
            {
                cloneRb.linearVelocity = TransformDirectionAcrossPortals(
                    fromPortal.GetComponent<PortalLogic>(),
                    toPortal.GetComponent<PortalLogic>(),
                    origRb.linearVelocity);
                cloneRb.angularVelocity = TransformDirectionAcrossPortals(
                    fromPortal.GetComponent<PortalLogic>(),
                    toPortal.GetComponent<PortalLogic>(),
                    origRb.angularVelocity);
            }
        }

        _lastOrigPos = _context.transform.position;
        _lastClonePos = _context.Clone.transform.position;
        if (origRb != null) _lastOrigVelocity = origRb.linearVelocity;
        if (cloneRb != null) _lastCloneVelocity = cloneRb.linearVelocity;
    }

    private void UpdateClonePositionForHeld(GameObject fromPortal, GameObject toPortal)
    {
        if (_context.Clone == null) return;
        
        PortalLogic fromLogic = fromPortal.GetComponent<PortalLogic>();
        PortalLogic toLogic = toPortal.GetComponent<PortalLogic>();

        // Calculate position relative to source portal
        Vector3 localPos = PortalLogic.InverseTransformPointStabilized(fromLogic, _context.transform.position);
        Vector3 mirroredLocalPos = new Vector3(-localPos.x, localPos.y, -localPos.z);
        Vector3 targetClonePos = PortalLogic.TransformPointStabilized(toLogic, mirroredLocalPos);

        // Calculate rotation
        Quaternion targetCloneRot = CalculateRotationThroughPortal(fromLogic, toLogic, _context.transform.rotation);

        // Apply to clone
        Rigidbody cloneRb = _context.Clone.GetComponent<Rigidbody>();
        if (cloneRb != null && !cloneRb.isKinematic)
        {
            cloneRb.MovePosition(targetClonePos);
            cloneRb.MoveRotation(targetCloneRot);
        }
        else
        {
            _context.Clone.transform.SetPositionAndRotation(targetClonePos, targetCloneRot);
        }
    }

    private void CompleteTeleport(GameObject fromPortal, GameObject toPortal, bool isHeld)
    {
        Debug.Log($"[PROP_COMPLETE_TELEPORT] Starting - Object: {_context.gameObject.name}, IsHeld: {isHeld}, HasClone: {_context.Clone != null}");
        // === FIX: Validazione portali prima del complete teleport ===
        // Se uno dei portali è stato distrutto/disabilitato, annulla il teleporto
        if (fromPortal == null || toPortal == null || 
            !fromPortal.activeInHierarchy || !toPortal.activeInHierarchy)
        {
            Debug.LogWarning($"[PROP_COMPLETE_TELEPORT] Portal(s) not valid! From: {fromPortal?.name ?? "NULL"} (active: {fromPortal?.activeInHierarchy}), To: {toPortal?.name ?? "NULL"} (active: {toPortal?.activeInHierarchy})");
            OnPortalExit();
            return;
        }

        if (_context.Clone == null)
        {
            Debug.LogWarning($"[PROP_COMPLETE_TELEPORT] Clone is NULL! Aborting.");
            return;
        }

        // Transfer velocity to clone
        Rigidbody cloneRb = _context.Clone.GetComponent<Rigidbody>();
        if (cloneRb != null)
        {
            cloneRb.isKinematic = false;
            Rigidbody originalRb = _context.gameObject.GetComponent<Rigidbody>();
            if (originalRb != null)
            {
                cloneRb.linearVelocity = TransformDirectionAcrossPortals(
                    fromPortal.GetComponent<PortalLogic>(),
                    toPortal.GetComponent<PortalLogic>(),
                    originalRb.linearVelocity);
                cloneRb.angularVelocity = TransformDirectionAcrossPortals(
                    fromPortal.GetComponent<PortalLogic>(),
                    toPortal.GetComponent<PortalLogic>(),
                    originalRb.angularVelocity);

                if (IsFloorPortal(toPortal.transform) && cloneRb.linearVelocity.magnitude < MIN_FLOOR_EXIT_SPEED)
                {
                    cloneRb.linearVelocity = toPortal.transform.forward * MIN_FLOOR_EXIT_SPEED;
                }
            }
        }

        if (!isHeld)
        {
            // === OGGETTO NON TENUTO IN MANO - Logica standard ===
            
            // Handle CompanionCube reference transfer
            _context.gameObject.TryGetComponent(out CompanionCube cube);
            if (cube != null)
            {
                CubeDropper gen = cube.GetCubeGenerator();
                if (gen != null)
                {
                    CompanionCube cloneCube = _context.Clone.GetComponent<CompanionCube>();
                    if (cloneCube != null)
                    {
                        cloneCube.SetCubeGenerator(gen);
                        gen.UpdateCubeReference(cloneCube);
                    }
                }
            }

            // Restore name (remove "_") so clone can be teleported again
            if (_context.Clone.name.EndsWith("_"))
            {
                string originalName = _context.Clone.name.Substring(0, _context.Clone.name.Length - 1);
                _context.Clone.name = originalName;
            }

            // Set cooldown on the clone to prevent immediate re-teleport
            TeleportableObject cloneTeleportable = _context.Clone.GetComponent<TeleportableObject>();
            if (cloneTeleportable != null)
            {
                cloneTeleportable.SetCooldown();
                // Force immediate creation of the "reverse" clone for visual continuity
                cloneTeleportable.OnPortalEnter(toPortal, fromPortal);
            }

            // FIX: Restore collision with the source portal's wall (for original)
            // Teleportation bypasses OnTriggerExit, so we must explicitly restore collisions
            PortalLogic sourcePortalLogic = fromPortal.GetComponent<PortalLogic>();
            if (sourcePortalLogic != null)
            {
                Collider propCollider = _context.GetComponent<Collider>();
                if (propCollider != null)
                {
                    sourcePortalLogic.RestoreCollisionForObject(propCollider);
                }
            }
            
            // NOTE: Clone collision with destination wall is NOT restored here
            // The clone will naturally exit the destination portal's trigger,
            // which will restore collision via OnTriggerExit (with distance check)
            // Restoring it here immediately would cause a physics push

            // Reset portal zone state before destroying
            _isInPortalZone = false;
            _currentFromPortal = null;
            _currentToPortal = null;

            // Destroy the original, keep the clone
            Object.Destroy(_context.gameObject);
        }
        else
        {
            // === OGGETTO TENUTO IN MANO - Logica VALVE-STYLE ===
            // L'oggetto attraversa il portale mentre il player lo tiene.
            // Invece di distruggere l'originale, usiamo il sistema di toggle
            // come fa Portal di Valve.
            
            GameObject player = GameObject.Find("Player");
            if (player != null)
            {
                FPSInput fpsInput = player.GetComponent<FPSInput>();
                if (fpsInput != null)
                {
                    // CASO 1: Remote Hold attivo (oggetto preso attraverso il portale, sta tornando)
                    if (fpsInput.IsRemoteHoldActive())
                    {
                        // L'oggetto sta arrivando verso il player
                        // Trasferisci la presa al clone e resetta lo stato
                        fpsInput.TransferHoldToNewObject(_context.Clone);
                        fpsInput.ResetPortalHoldState();
                        Debug.Log("[PropTeleportStrategy] Remote hold: object arrived at player side");
                    }
                    // CASO 2: L'oggetto è già dall'altra parte del portale rispetto al player
                    else if (fpsInput.IsHeldObjectOnOppositeSide())
                    {
                        // L'oggetto sta tornando dalla stessa parte del player
                        // Toggle lo stato -> ora sono dalla stessa parte
                        fpsInput.ToggleHeldObjectOnOppositeSide(toPortal);
                        fpsInput.TransferHoldToNewObject(_context.Clone);
                        Debug.Log("[PropTeleportStrategy] Held object returned to player side");
                    }
                    // CASO 3: L'oggetto attraversa il portale PRIMA del player (caso più comune)
                    else
                    {
                        // L'oggetto va dall'altra parte, toggle lo stato
                        // fromPortal = il portale che l'oggetto sta attraversando (entrata)
                        fpsInput.ToggleHeldObjectOnOppositeSide(fromPortal);
                        fpsInput.TransferHoldToNewObject(_context.Clone);
                        Debug.Log("[PropTeleportStrategy] Held object crossed portal, now on opposite side");
                    }
                }
            }

            TeleportableObject cloneTeleportable = _context.Clone.GetComponent<TeleportableObject>();
            if (cloneTeleportable != null)
            {
                cloneTeleportable.isHeld = true;
            }

            // Handle CompanionCube reference transfer
            _context.gameObject.TryGetComponent(out CompanionCube cube);
            if (cube != null)
            {
                CubeDropper gen = cube.GetCubeGenerator();
                if (gen != null)
                {
                    CompanionCube cloneCube = _context.Clone.GetComponent<CompanionCube>();
                    if (cloneCube != null)
                    {
                        cloneCube.SetCubeGenerator(gen);
                        gen.UpdateCubeReference(cloneCube);
                    }
                }
            }

            // Restore name (remove "_") so clone can be teleported again
            if (_context.Clone.name.EndsWith("_"))
            {
                string originalName = _context.Clone.name.Substring(0, _context.Clone.name.Length - 1);
                _context.Clone.name = originalName;
            }

            // Set cooldown on the clone to prevent immediate re-teleport
            if (cloneTeleportable != null)
            {
                cloneTeleportable.SetCooldown();
                // Force immediate creation of the "reverse" clone for visual continuity
                cloneTeleportable.OnPortalEnter(toPortal, fromPortal);
            }

            // FIX: Restore collision with the source portal's wall (for original)
            PortalLogic sourcePortalLogic = fromPortal.GetComponent<PortalLogic>();
            if (sourcePortalLogic != null)
            {
                Collider propCollider = _context.GetComponent<Collider>();
                if (propCollider != null)
                {
                    sourcePortalLogic.RestoreCollisionForObject(propCollider);
                }
            }
            
            // NOTE: Clone collision with destination wall is NOT restored here

            // Reset portal zone state before destroying
            _isInPortalZone = false;
            _currentFromPortal = null;
            _currentToPortal = null;

            // Destroy the original, keep the clone (clone is already at destination!)
            Object.Destroy(_context.gameObject);
        }
    }

    private void ForceResetPortalState()
    {
        Debug.LogWarning($"[PROP_TELEPORT] ForceResetPortalState - Object: {_context.gameObject.name}. Cleaning up state without destroying original.");
        
        // Cleanup Clone
        if (_context.Clone != null)
        {
            Debug.Log($"[PROP_TELEPORT] Destroying clone: {_context.Clone.name}");
            Object.Destroy(_context.Clone);
            _context.Clone = null;
        }

        // Restore collision with last known source portal wall if possible
        if (_currentFromPortal != null)
        {
            PortalLogic pl = _currentFromPortal.GetComponent<PortalLogic>();
            if (pl != null)
            {
                Collider ownCollider = _context.GetComponent<Collider>();
                if (ownCollider != null)
                {
                    pl.RestoreCollisionForObject(ownCollider);
                }
            }
        }

        // Reset State
        _isInPortalZone = false;
        _currentFromPortal = null;
        _currentToPortal = null;
    }

    Collider GetParentCollider(Transform t, int levels)
    {
        for (int i = 0; i < levels; i++)
        {
            if (t.parent == null) return null;
            t = t.parent;
        }
        return t.GetComponent<Collider>();
    }

    GameObject GetRootParent(Transform t)
    {
        while (t.parent != null)
        {
            t = t.parent;
        }
        return t.gameObject;
    }

    public bool IsCurrentFromPortal(GameObject portal)
    {
        if (!_isInPortalZone) return false;
        return _currentFromPortal == portal;
    }

    public bool IsCurrentToPortal(GameObject portal)
    {
        if (!_isInPortalZone) return false;
        return _currentToPortal == portal;
    }

    private static Vector3 TransformDirectionAcrossPortals(PortalLogic fromPortal, PortalLogic toPortal, Vector3 direction)
    {
        Vector3 localDir = PortalLogic.InverseTransformDirectionStabilized(fromPortal, direction);
        localDir = new Vector3(-localDir.x, localDir.y, -localDir.z);
        return PortalLogic.TransformDirectionStabilized(toPortal, localDir);
    }

    private static bool IsFloorPortal(Transform portalTransform)
    {
        // Use Surface forward (normal) - Stabilized or not?
        // IsFloorPortal just checks orientation.
        // We can just check the forward vector.
        float upDot = Vector3.Dot(portalTransform.forward, Vector3.up);
        return Mathf.Abs(upDot) > FLOOR_PORTAL_DOT_THRESHOLD;
    }
}

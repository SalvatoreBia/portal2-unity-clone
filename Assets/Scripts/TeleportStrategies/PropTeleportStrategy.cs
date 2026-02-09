using UnityEngine;

public class PropTeleportStrategy : ITeleportStrategy
{
    /// <summary>The teleportable object this strategy is attached to.</summary>
    private readonly TeleportableObject _context;
    
    /// <summary>Position from the previous frame used for crossing detection.</summary>
    private Vector3 _lastPosition;

    /// <summary>Cached position of the original object for physics synchronization.</summary>
    private Vector3 _lastOrigPos;
    /// <summary>Cached position of the clone object for physics synchronization.</summary>
    private Vector3 _lastClonePos;
    /// <summary>Cached linear velocity of the original object for physics synchronization.</summary>
    private Vector3 _lastOrigVelocity;
    /// <summary>Cached linear velocity of the clone object for physics synchronization.</summary>
    private Vector3 _lastCloneVelocity;
    
    /// <summary>Timestamp when the clone was instantiated.</summary>
    private float _cloneSpawnTime;
    /// <summary>Delay before the clone switches from kinematic to dynamic physics.</summary>
    private const float CLONE_PHYSICS_DELAY = 0.05f;

    /// <summary>The portal the object is currently entering.</summary>
    private GameObject _currentFromPortal;
    /// <summary>The destination portal.</summary>
    private GameObject _currentToPortal;
    /// <summary>Indicates if the object is within a portal trigger volume.</summary>
    private bool _isInPortalZone;
    /// <summary>Indicates if the object is currently held by the player.</summary>
    private bool _isHeld;

    /// <summary>Last recorded position of the source portal to track movement.</summary>
    private Vector3 _lastFromPortalPos;
    /// <summary>Last recorded rotation of the source portal to track movement.</summary>
    private Quaternion _lastFromPortalRot;

    /// <summary>Color of the current portal ("blue" or "orange") to track replacement.</summary>
    private string _currentPortalColor;
    /// <summary>Local position relative to the portal for tracking purposes.</summary>
    private Vector3 _lastLocalPos;
    /// <summary>Local rotation relative to the portal for tracking purposes.</summary>
    private Quaternion _lastLocalRot;

    /// <summary>Minimum distance change to consider significant movement.</summary>
    private const float MOVEMENT_THRESHOLD = 0.001f;
    /// <summary>Strength of velocity synchronization between original and clone.</summary>
    private const float VELOCITY_SYNC_STRENGTH = 0.8f;
    /// <summary>Dot product threshold to identify floor or ceiling portals.</summary>
    private const float FLOOR_PORTAL_DOT_THRESHOLD = 0.85f;
    /// <summary>Minimum speed when exiting a floor portal to ensure clear exit.</summary>
    private const float MIN_FLOOR_EXIT_SPEED = 3.0f;

    /// <summary>
    /// Calculates the world rotation for an object after it passes through a portal.
    /// </summary>
    /// <param name="fromPortal">The source portal.</param>
    /// <param name="toPortal">The destination portal.</param>
    /// <param name="originalRotation">The object's rotation before traversal.</param>
    /// <returns>The transformed world rotation.</returns>
    private static Quaternion CalculateRotationThroughPortal(PortalLogic fromPortal, PortalLogic toPortal, Quaternion originalRotation)
    {
        Quaternion halfTurn = Quaternion.Euler(0, 180, 0);
        Quaternion src = fromPortal.GetStabilizedRotation();
        Quaternion dst = toPortal.GetStabilizedRotation();
        
        Quaternion relativeRot = Quaternion.Inverse(src) * originalRotation;
        return dst * halfTurn * relativeRot;
    }

    /// <summary>
    /// Initializes a new instance of the PropTeleportStrategy.
    /// </summary>
    /// <param name="context">The teleportable context.</param>
    public PropTeleportStrategy(TeleportableObject context)
    {
        _context = context;
        _lastPosition = context.transform.position;
    }

    /// <summary>
    /// Updates portal-related physics, including inheritance of portal movement 
    /// and synchronization between original and clone objects.
    /// </summary>
    public void FixedUpdate()
    {
        if (!_isInPortalZone) return;

        if (_currentFromPortal != null && !_currentFromPortal.activeInHierarchy)
        {
            Debug.LogWarning("[PropTeleportStrategy] Source portal destroyed during FixedUpdate. Exiting zone.");
            OnPortalExit();
            return;
        }

        if (_currentToPortal != null && !_currentToPortal.activeInHierarchy)
        {
            Debug.LogWarning("[PropTeleportStrategy] Destination portal destroyed during FixedUpdate. Exiting zone.");
            OnPortalExit();
            return;
        }

        if (_currentFromPortal != null)
        {
            PortalLogic pl = _currentFromPortal.GetComponent<PortalLogic>();
            if (pl != null)
            {
                _lastLocalPos = PortalLogic.InverseTransformPointStabilized(pl, _context.transform.position);
                _lastLocalRot = Quaternion.Inverse(pl.GetStabilizedRotation()) * _context.transform.rotation;
            }
        }

        if (_currentFromPortal == null)
        {
            GameObject newPortal = null;
            if (!string.IsNullOrEmpty(_currentPortalColor))
            {
                newPortal = Managers.Portal.GetPortal(_currentPortalColor);
            }

            if (newPortal != null && newPortal != _currentFromPortal)
            {
                _currentFromPortal = newPortal;
                _lastFromPortalPos = newPortal.transform.position; 
                _lastFromPortalRot = newPortal.transform.rotation;
                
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

                string otherColor = (_currentPortalColor == "blue") ? "orange" : "blue";
                _currentToPortal = Managers.Portal.GetPortal(otherColor);
            }
            else
            {
                ForceResetPortalState();
                return;
            }
        }
        else if (_currentToPortal == null)
        {
             string otherColor = (_currentPortalColor == "blue") ? "orange" : "blue";
             _currentToPortal = Managers.Portal.GetPortal(otherColor);
        }

        if (_currentFromPortal == null) 
        {
            ForceResetPortalState();
            return;
        }
        
        Vector3 portalPosDelta = _currentFromPortal.transform.position - _lastFromPortalPos;
        if (portalPosDelta.sqrMagnitude > 1e-6f)
        {
             _context.transform.position += portalPosDelta;
        }

        _lastFromPortalPos = _currentFromPortal.transform.position;
        _lastFromPortalRot = _currentFromPortal.transform.rotation;

        if (_context.Clone == null) return;
        if (_isHeld) return; 

        SynchronizePhysics(_currentFromPortal, _currentToPortal);
    }

    /// <summary>
    /// Tracks the position for crossing detection and handles visual synchronization for kinematic clones.
    /// </summary>
    public void LateUpdate()
    {
        _lastPosition = _context.transform.position;

        if (_context.Clone != null && _isInPortalZone && _currentFromPortal != null && _currentToPortal != null)
        {
            Rigidbody cloneRb = _context.Clone.GetComponent<Rigidbody>();
            if (cloneRb != null && cloneRb.isKinematic)
            {
                SetClonePositionAndRotation(_currentFromPortal, _currentToPortal);
            }
        }
    }

    /// <summary>
    /// Initializes portal transition when entering a portal's trigger volume. 
    /// Creates a visual clone and sets up tracking.
    /// </summary>
    /// <param name="fromPortal">The portal being entered.</param>
    /// <param name="toPortal">The target destination portal.</param>
    public void OnPortalEnter(GameObject fromPortal, GameObject toPortal)
    {
        Debug.Log($"[PROP_TELEPORT] OnPortalEnter - Object: {_context.gameObject.name}, From: {fromPortal?.name}, To: {toPortal?.name}");
        if (toPortal != null && _context.Clone == null)
        {
            if (_context.gameObject.name.EndsWith("_")) 
            {
                Debug.Log($"[PROP_TELEPORT] Skipping - this is already a clone: {_context.gameObject.name}");
                return;
            }
            
            Debug.Log($"[PROP_TELEPORT] Creating clone for {_context.gameObject.name}");
            CreateClone(fromPortal, toPortal);
            SetClonePositionAndRotation(fromPortal, toPortal);
            
            _currentFromPortal = fromPortal;
            _currentToPortal = toPortal;
            
            PortalLogic toPortalLogic = toPortal.GetComponent<PortalLogic>();
            if (toPortalLogic != null && _context.Clone != null)
            {
                Collider cloneCollider = _context.Clone.GetComponent<Collider>();
                if (cloneCollider != null)
                {
                    toPortalLogic.RegisterClone(cloneCollider);
                    Debug.Log($"[PROP_TELEPORT] Registered clone override with dest wall");
                }
            }
            _isInPortalZone = true;

            _lastFromPortalPos = fromPortal.transform.position;
            _lastFromPortalRot = fromPortal.transform.rotation;

            GameObject bluePortal = Managers.Portal.GetPortal("blue");
            GameObject orangePortal = Managers.Portal.GetPortal("orange");
            
            if (fromPortal == bluePortal) _currentPortalColor = "blue";
            else if (fromPortal == orangePortal) _currentPortalColor = "orange";
            else _currentPortalColor = null;

            PortalLogic pl = fromPortal.GetComponent<PortalLogic>();
            _lastLocalPos = PortalLogic.InverseTransformPointStabilized(pl, _context.transform.position);
            _lastLocalRot = Quaternion.Inverse(pl.GetStabilizedRotation()) * _context.transform.rotation;
            
            Debug.Log($"[PROP_TELEPORT] OnPortalEnter complete for {_context.gameObject.name}");
        }
    }

    /// <summary>
    /// Processes crossing detection while the object stays within the portal trigger.
    /// handles clone updates and initiates teleportation when the portal plane is crossed.
    /// </summary>
    /// <param name="fromPortal">The current source portal.</param>
    /// <param name="toPortal">The destination portal.</param>
    public void OnPortalStay(GameObject fromPortal, GameObject toPortal)
    {
        if (_context.gameObject.name.EndsWith("_")) return;
        
        if (toPortal == null || !toPortal.activeInHierarchy)
        {
            Debug.LogWarning("[PropTeleportStrategy] Destination portal not valid in OnPortalStay. Exiting zone.");
            OnPortalExit();
            return;
        }
        
        if (Time.time < _context.GetNextTeleportTime()) return;

        _isHeld = _context.isHeld;  
        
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
        
        if (!_isHeld)
        {
            GameObject root = GetRootParent(_context.gameObject.transform);
            _isHeld = root.name == "Player";
        }

        if (_context.Clone == null)
        {
            CreateClone(fromPortal, toPortal);
        }

        _currentFromPortal = fromPortal;
        _currentToPortal = toPortal;
        _isInPortalZone = true;

        if (_context.Clone != null && _isHeld)
        {
            UpdateClonePositionForHeld(fromPortal, toPortal);
        }

        Vector3 localPosNow = PortalLogic.InverseTransformPointStabilized(fromPortal.GetComponent<PortalLogic>(), _context.transform.position);
        Vector3 localPosLast = PortalLogic.InverseTransformPointStabilized(fromPortal.GetComponent<PortalLogic>(), _lastPosition);

        float currentDot = localPosNow.z;
        float lastDot = localPosLast.z;

        bool crossedPlane = (currentDot < 0.0f && lastDot >= 0.0f);
        
        Vector3 positionDelta = _context.transform.position - _lastPosition;
        Vector3 localDelta = PortalLogic.InverseTransformDirectionStabilized(fromPortal.GetComponent<PortalLogic>(), positionDelta);
        bool movingThroughPortal = localDelta.z < -0.0001f;
        
        bool clearCrossing = (currentDot < -0.02f && lastDot >= 0.0f);

        if (crossedPlane && (movingThroughPortal || clearCrossing))
        {
            if (!fromPortal.activeInHierarchy || !toPortal.activeInHierarchy)
            {
                Debug.LogWarning("[PropTeleportStrategy] Attempting to teleport through invalid portal. Aborting.");
                OnPortalExit();
                return;
            }

            Debug.Log($"[PROP_TELEPORT] Crossing detected! currentDot: {currentDot:F3}, lastDot: {lastDot:F3}");
            CompleteTeleport(fromPortal, toPortal, _context.isHeld);
        }
    }

    /// <summary>
    /// Handles cleanup when the object leaves a portal's trigger volume.
    /// </summary>
    public void OnPortalExit()
    {
        Debug.Log($"[PROP_TELEPORT] OnPortalExit - Object: {_context.gameObject.name}, HasClone: {_context.Clone != null}");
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

        if (_context.Clone != null)
        {
            Debug.Log($"[PROP_TELEPORT] Destroying clone: {_context.Clone.name}");
            Object.Destroy(_context.Clone);
            _context.Clone = null;
        }
        Debug.Log($"[PROP_TELEPORT] OnPortalExit complete");
    }

    /// <summary>
    /// Synchronizes the physics state between the original object and its mirror clone.
    /// Implements authority logic to determine which object should lead the simulation.
    /// </summary>
    /// <param name="fromPortal">The source portal.</param>
    /// <param name="toPortal">The destination portal.</param>
    private void SynchronizePhysics(GameObject fromPortal, GameObject toPortal)
    {
        if (_context.Clone == null) return;

        Rigidbody origRb = _context.gameObject.GetComponent<Rigidbody>();
        Rigidbody cloneRb = _context.Clone.GetComponent<Rigidbody>();

        if (origRb == null || cloneRb == null) return;

        if (cloneRb.isKinematic)
        {
            if (Time.time - _cloneSpawnTime > CLONE_PHYSICS_DELAY)
            {
                cloneRb.isKinematic = false;
                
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
                return; 
            }
        }

        PortalLogic fromLogic = fromPortal.GetComponent<PortalLogic>();
        PortalLogic toLogic = toPortal.GetComponent<PortalLogic>();
        
        Vector3 localPos = PortalLogic.InverseTransformPointStabilized(fromLogic, _context.transform.position);
        Vector3 mirroredLocalPos = new Vector3(-localPos.x, localPos.y, -localPos.z);
        Vector3 targetClonePos = PortalLogic.TransformPointStabilized(toLogic, mirroredLocalPos);
        Quaternion targetCloneRot = CalculateRotationThroughPortal(fromLogic, toLogic, _context.transform.rotation);

        float positionError = Vector3.Distance(cloneRb.position, targetClonePos);
        float rotationError = Quaternion.Angle(cloneRb.rotation, targetCloneRot);

        const float RESTING_ERROR_THRESHOLD = 0.02f;
        const float RESTING_ROTATION_THRESHOLD = 1.0f;
        const float RESTING_VELOCITY_THRESHOLD = 0.1f;
        const float RESTING_ANGULAR_VELOCITY_THRESHOLD = 0.1f;

        if (positionError < RESTING_ERROR_THRESHOLD &&
            rotationError < RESTING_ROTATION_THRESHOLD &&
            origRb.linearVelocity.magnitude < RESTING_VELOCITY_THRESHOLD &&
            cloneRb.linearVelocity.magnitude < RESTING_VELOCITY_THRESHOLD &&
            origRb.angularVelocity.magnitude < RESTING_ANGULAR_VELOCITY_THRESHOLD &&
            cloneRb.angularVelocity.magnitude < RESTING_ANGULAR_VELOCITY_THRESHOLD)
        {
            return;
        }

        CloneCollisionRelay relay = _context.Clone.GetComponent<CloneCollisionRelay>();
        bool cloneIsMaster = relay != null && relay.WasPushedThisFrame;

        if (!cloneIsMaster)
        {
            Vector3 expectedCloneVel = TransformDirectionAcrossPortals(
                fromPortal.GetComponent<PortalLogic>(),
                toPortal.GetComponent<PortalLogic>(),
                origRb.linearVelocity);
            float velocityError = (cloneRb.linearVelocity - expectedCloneVel).magnitude;
            cloneIsMaster = velocityError > 0.5f && cloneRb.linearVelocity.magnitude > origRb.linearVelocity.magnitude + 0.1f;
        }

        if (cloneIsMaster)
        {
            SyncHard(fromPortal, toPortal, 
                _context.Clone.transform, cloneRb, 
                _context.transform, origRb, 
                true);
        }
        else
        {
            SyncHard(fromPortal, toPortal,
                _context.transform, origRb, 
                _context.Clone.transform, cloneRb, 
                false);
        }

        _lastOrigPos = _context.transform.position;
        _lastClonePos = _context.Clone.transform.position;
        _lastOrigVelocity = origRb.linearVelocity;
        _lastCloneVelocity = cloneRb.linearVelocity;
    }

    /// <summary>
    /// Performs a strict synchronization of transform and velocity from a master object to a slave object across portals.
    /// </summary>
    private void SyncHard(
        GameObject fromPortal, GameObject toPortal,
        Transform masterT, Rigidbody masterRb,
        Transform slaveT, Rigidbody slaveRb,
        bool isCloneToOrig)
    {
        Transform masterPortalTransform = isCloneToOrig ? toPortal.transform : fromPortal.transform;
        Transform slavePortalTransform = isCloneToOrig ? fromPortal.transform : toPortal.transform;
        
        PortalLogic masterLogic = masterPortalTransform.GetComponent<PortalLogic>();
        PortalLogic slaveLogic = slavePortalTransform.GetComponent<PortalLogic>();

        Vector3 localPos = PortalLogic.InverseTransformPointStabilized(masterLogic, masterT.position);
        Vector3 mirroredLocalPos = new Vector3(-localPos.x, localPos.y, -localPos.z);
        Vector3 targetSlavePos = PortalLogic.TransformPointStabilized(slaveLogic, mirroredLocalPos);

        Quaternion targetSlaveRot = CalculateRotationThroughPortal(masterLogic, slaveLogic, masterT.rotation);

        slaveT.position = targetSlavePos;
        slaveT.rotation = targetSlaveRot;

        slaveRb.linearVelocity = TransformDirectionAcrossPortals(
            masterLogic,
            slaveLogic,
            masterRb.linearVelocity);
        slaveRb.angularVelocity = TransformDirectionAcrossPortals(
            masterLogic,
            slaveLogic,
            masterRb.angularVelocity);
    }

    /// <summary>
    /// Calculates the correct world position and rotation for the clone object relative to the destination portal.
    /// </summary>
    /// <param name="fromPortal">The source portal.</param>
    /// <param name="toPortal">The target portal.</param>
    /// <param name="original">The original object transform.</param>
    /// <param name="position">Output world position.</param>
    /// <param name="rotation">Output world rotation.</param>
    private void CalculateCloneTransform(GameObject fromPortal, GameObject toPortal, Transform original, out Vector3 position, out Quaternion rotation)
    {
        PortalLogic fromLogic = fromPortal.GetComponent<PortalLogic>();
        PortalLogic toLogic = toPortal.GetComponent<PortalLogic>();

        Vector3 localPos = PortalLogic.InverseTransformPointStabilized(fromLogic, original.position);

        Vector3 targetLocalPos = new Vector3(-localPos.x, localPos.y, -localPos.z);
        position = PortalLogic.TransformPointStabilized(toLogic, targetLocalPos);

        rotation = CalculateRotationThroughPortal(fromLogic, toLogic, original.rotation);
    }

    /// <summary>
    /// Creates the mirror clone of the teleportable object.
    /// </summary>
    /// <param name="fromPortal">The source portal.</param>
    /// <param name="toPortal">The target portal.</param>
    private void CreateClone(GameObject fromPortal, GameObject toPortal)
    {
        CalculateCloneTransform(fromPortal, toPortal, _context.transform, out Vector3 spawnPos, out Quaternion spawnRot);
        
        _context.Clone = Object.Instantiate(_context.gameObject, spawnPos, spawnRot);
        
        if (_context.Clone.GetComponent<CloneCollisionRelay>() == null)
        {
            _context.Clone.AddComponent<CloneCollisionRelay>();
        }
        
        if (_context.gameObject.name.EndsWith("_"))
        {
            _context.gameObject.name = _context.gameObject.name.Remove(_context.gameObject.name.Length - 1);
        }
        _context.Clone.name = _context.gameObject.name + "_";

        IgnoreCollisionsBetweenObjects(_context.gameObject, _context.Clone);

        _lastOrigPos = _context.transform.position;
        _lastClonePos = _context.Clone.transform.position;

        Rigidbody origRb = _context.gameObject.GetComponent<Rigidbody>();
        Rigidbody cloneRb = _context.Clone.GetComponent<Rigidbody>();
        
        if (cloneRb != null) 
        {
            cloneRb.isKinematic = true;
            _cloneSpawnTime = Time.time;
        }

        if (origRb != null) _lastOrigVelocity = origRb.linearVelocity;
        if (cloneRb != null) _lastCloneVelocity = cloneRb.linearVelocity;
    }

    /// <summary>
    /// Disables all physical collisions between two GameObjects (original and clone).
    /// </summary>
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

    /// <summary>
    /// Directs the clone to match the original's transformed position and rotation.
    /// </summary>
    /// <param name="fromPortal">The source portal.</param>
    /// <param name="toPortal">The target portal.</param>
    private void SetClonePositionAndRotation(GameObject fromPortal, GameObject toPortal)
    {
        if (_context.Clone == null) return;

        CalculateCloneTransform(fromPortal, toPortal, _context.transform, out Vector3 targetPos, out Quaternion newRotation);

        _context.Clone.transform.SetPositionAndRotation(targetPos, newRotation);

        Rigidbody origRb = _context.gameObject.GetComponent<Rigidbody>();
        Rigidbody cloneRb = _context.Clone.GetComponent<Rigidbody>();
        if (origRb != null && cloneRb != null)
        {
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

    /// <summary>
    /// Specialized transform update for clones of objects held by the player.
    /// </summary>
    /// <param name="fromPortal">The source portal.</param>
    /// <param name="toPortal">The target portal.</param>
    private void UpdateClonePositionForHeld(GameObject fromPortal, GameObject toPortal)
    {
        if (_context.Clone == null) return;
        
        PortalLogic fromLogic = fromPortal.GetComponent<PortalLogic>();
        PortalLogic toLogic = toPortal.GetComponent<PortalLogic>();

        Vector3 localPos = PortalLogic.InverseTransformPointStabilized(fromLogic, _context.transform.position);
        Vector3 mirroredLocalPos = new Vector3(-localPos.x, localPos.y, -localPos.z);
        Vector3 targetClonePos = PortalLogic.TransformPointStabilized(toLogic, mirroredLocalPos);

        Quaternion targetCloneRot = CalculateRotationThroughPortal(fromLogic, toLogic, _context.transform.rotation);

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

    /// <summary>
    /// Finalizes the teleportation process by swapping the original object with its clone at the destination.
    /// Handles ownership transfer for held objects and generator references for Companion Cubes.
    /// </summary>
    /// <param name="fromPortal">The portal being exited.</param>
    /// <param name="toPortal">The portal being entered.</param>
    /// <param name="isHeld">Indicates if the object is held by the player.</param>
    private void CompleteTeleport(GameObject fromPortal, GameObject toPortal, bool isHeld)
    {
        Debug.Log($"[PROP_COMPLETE_TELEPORT] Starting - Object: {_context.gameObject.name}, IsHeld: {isHeld}, HasClone: {_context.Clone != null}");
        
        if (fromPortal == null || toPortal == null || 
            !fromPortal.activeInHierarchy || !toPortal.activeInHierarchy)
        {
            Debug.LogWarning($"[PROP_COMPLETE_TELEPORT] Portal(s) not valid! From: {fromPortal?.name ?? "NULL"}, To: {toPortal?.name ?? "NULL"}");
            OnPortalExit();
            return;
        }

        if (_context.Clone == null)
        {
            Debug.LogWarning($"[PROP_COMPLETE_TELEPORT] Clone is NULL! Aborting.");
            return;
        }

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

            if (_context.Clone.name.EndsWith("_"))
            {
                string originalName = _context.Clone.name.Substring(0, _context.Clone.name.Length - 1);
                _context.Clone.name = originalName;
            }

            TeleportableObject cloneTeleportable = _context.Clone.GetComponent<TeleportableObject>();
            if (cloneTeleportable != null)
            {
                cloneTeleportable.SetCooldown();
                cloneTeleportable.OnPortalEnter(toPortal, fromPortal);
            }

            PortalLogic sourcePortalLogic = fromPortal.GetComponent<PortalLogic>();
            if (sourcePortalLogic != null)
            {
                Collider propCollider = _context.GetComponent<Collider>();
                if (propCollider != null)
                {
                    sourcePortalLogic.RestoreCollisionForObject(propCollider);
                }
            }
            
            _isInPortalZone = false;
            _currentFromPortal = null;
            _currentToPortal = null;

            Object.Destroy(_context.gameObject);
        }
        else
        {
            GameObject player = GameObject.Find("Player");
            if (player != null)
            {
                FPSInput fpsInput = player.GetComponent<FPSInput>();
                if (fpsInput != null)
                {
                    if (fpsInput.IsRemoteHoldActive())
                    {
                        fpsInput.TransferHoldToNewObject(_context.Clone);
                        fpsInput.ResetPortalHoldState();
                        Debug.Log("[PropTeleportStrategy] Remote hold: object arrived at player side");
                    }
                    else if (fpsInput.IsHeldObjectOnOppositeSide())
                    {
                        fpsInput.ToggleHeldObjectOnOppositeSide(toPortal);
                        fpsInput.TransferHoldToNewObject(_context.Clone);
                        Debug.Log("[PropTeleportStrategy] Held object returned to player side");
                    }
                    else
                    {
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

            if (_context.Clone.name.EndsWith("_"))
            {
                string originalName = _context.Clone.name.Substring(0, _context.Clone.name.Length - 1);
                _context.Clone.name = originalName;
            }

            if (cloneTeleportable != null)
            {
                cloneTeleportable.SetCooldown();
                cloneTeleportable.OnPortalEnter(toPortal, fromPortal);
            }

            PortalLogic sourcePortalLogic = fromPortal.GetComponent<PortalLogic>();
            if (sourcePortalLogic != null)
            {
                Collider propCollider = _context.GetComponent<Collider>();
                if (propCollider != null)
                {
                    sourcePortalLogic.RestoreCollisionForObject(propCollider);
                }
            }
            
            _isInPortalZone = false;
            _currentFromPortal = null;
            _currentToPortal = null;

            Object.Destroy(_context.gameObject);
        }
    }

    /// <summary>
    /// Forcefully resets the portal state, destroying the clone and restoring wall collisions if necessary.
    /// Used when portals are destroyed or replaced unexpectedly.
    /// </summary>
    private void ForceResetPortalState()
    {
        Debug.LogWarning($"[PROP_TELEPORT] ForceResetPortalState - Object: {_context.gameObject.name}. Cleaning up state without destroying original.");
        
        if (_context.Clone != null)
        {
            Debug.Log($"[PROP_TELEPORT] Destroying clone: {_context.Clone.name}");
            Object.Destroy(_context.Clone);
            _context.Clone = null;
        }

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

        _isInPortalZone = false;
        _currentFromPortal = null;
        _currentToPortal = null;
    }

    /// <summary>
    /// Utility to find a collider on a parent transform at a specific depth.
    /// </summary>
    /// <param name="t">Starting transform.</param>
    /// <param name="levels">Depth levels to traverse up.</param>
    /// <returns>The found Collider or null.</returns>
    Collider GetParentCollider(Transform t, int levels)
    {
        for (int i = 0; i < levels; i++)
        {
            if (t.parent == null) return null;
            t = t.parent;
        }
        return t.GetComponent<Collider>();
    }

    /// <summary>
    /// Traverses up the hierarchy to find the root GameObject.
    /// </summary>
    /// <param name="t">Starting transform.</param>
    /// <returns>The root GameObject.</returns>
    GameObject GetRootParent(Transform t)
    {
        while (t.parent != null)
        {
            t = t.parent;
        }
        return t.gameObject;
    }

    /// <summary>
    /// Checks if a given portal is currently the source portal for this object.
    /// </summary>
    public bool IsCurrentFromPortal(GameObject portal)
    {
        if (!_isInPortalZone) return false;
        return _currentFromPortal == portal;
    }

    /// <summary>
    /// Checks if a given portal is currently the destination portal for this object.
    /// </summary>
    public bool IsCurrentToPortal(GameObject portal)
    {
        if (!_isInPortalZone) return false;
        return _currentToPortal == portal;
    }

    /// <summary>
    /// Transforms a world-space direction vector from one portal to another.
    /// </summary>
    private static Vector3 TransformDirectionAcrossPortals(PortalLogic fromPortal, PortalLogic toPortal, Vector3 direction)
    {
        Vector3 localDir = PortalLogic.InverseTransformDirectionStabilized(fromPortal, direction);
        localDir = new Vector3(-localDir.x, localDir.y, -localDir.z);
        return PortalLogic.TransformDirectionStabilized(toPortal, localDir);
    }

    /// <summary>
    /// Determines if a portal is oriented horizontally like a floor.
    /// </summary>
    private static bool IsFloorPortal(Transform portalTransform)
    {
        float upDot = Vector3.Dot(portalTransform.forward, Vector3.up);
        return Mathf.Abs(upDot) > FLOOR_PORTAL_DOT_THRESHOLD;
    }
}

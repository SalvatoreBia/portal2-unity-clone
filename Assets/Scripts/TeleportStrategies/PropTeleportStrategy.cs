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

    // Portal references for FixedUpdate
    private GameObject _currentFromPortal;
    private GameObject _currentToPortal;
    private bool _isInPortalZone;
    private bool _isHeld;

    // Threshold for detecting significant movement
    private const float MOVEMENT_THRESHOLD = 0.001f;
    private const float VELOCITY_SYNC_STRENGTH = 0.8f;

    public PropTeleportStrategy(TeleportableObject context)
    {
        _context = context;
        _lastPosition = context.transform.position;
    }

    public void FixedUpdate()
    {
        if (!_isInPortalZone || _context.Clone == null) return;
        if (_currentFromPortal == null || _currentToPortal == null) return;
        if (_isHeld) return; // Let held object logic handle this

        SynchronizePhysics(_currentFromPortal, _currentToPortal);
    }

    public void LateUpdate()
    {
        // Track position for crossing detection
        _lastPosition = _context.transform.position;
    }

    public void OnPortalEnter(GameObject fromPortal, GameObject toPortal)
    {
        if (toPortal != null && _context.Clone == null)
        {
            // Skip if this is already a clone
            if (_context.gameObject.name.EndsWith("_")) return;
            
            CreateClone();
            SetClonePositionAndRotation(fromPortal, toPortal);
            
            // Store portal references
            _currentFromPortal = fromPortal;
            _currentToPortal = toPortal;
            _isInPortalZone = true;
        }
    }

    public void OnPortalStay(GameObject fromPortal, GameObject toPortal)
    {
        // Skip if this is already a clone
        if (_context.gameObject.name.EndsWith("_")) return;
        
        // Cooldown check
        if (Time.time < _context.GetNextTeleportTime()) return;

        // Disable collision with the wall where the portal is placed
        Collider wallCollider = GetParentCollider(fromPortal.transform, 1);
        if (wallCollider != null)
        {
            Collider propCollider = _context.gameObject.GetComponent<Collider>();
            if (propCollider != null)
            {
                Physics.IgnoreCollision(propCollider, wallCollider);
            }
        }

        // Disable collision for Clone with destination wall
        Collider destWallCollider = GetParentCollider(toPortal.transform, 1);
        if (destWallCollider != null)
        {
            if (_context.Clone != null) {
                Collider cloneCollider = _context.Clone.GetComponent<Collider>();
                if (cloneCollider != null)
                {
                    Physics.IgnoreCollision(cloneCollider, destWallCollider);
                }
            }
        }

        // Check if held by player
        GameObject root = GetRootParent(_context.gameObject.transform);
        _isHeld = root.name == "Player";

        // Create clone if not exists
        if (_context.Clone == null)
        {
            CreateClone();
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

        // Calculate crossing detection
        Vector3 localPosNow = fromPortal.transform.InverseTransformPoint(_context.transform.position);
        Vector3 localPosLast = fromPortal.transform.InverseTransformPoint(_lastPosition);

        float currentDot = localPosNow.z;
        float lastDot = localPosLast.z;

        // Teleport when crossing the portal plane (Z goes from positive to negative)
        if (currentDot < 0.0f && lastDot >= 0.0f)
        {
            CompleteTeleport(fromPortal, toPortal, _isHeld);
        }
    }

    public void OnPortalExit()
    {
        _isInPortalZone = false;
        _currentFromPortal = null;
        _currentToPortal = null;

        // Destroy clone when exiting portal without teleporting
        if (_context.Clone != null)
        {
            Object.Destroy(_context.Clone);
            _context.Clone = null;
        }
    }

    private void SynchronizePhysics(GameObject fromPortal, GameObject toPortal)
    {
        if (_context.Clone == null) return;

        Rigidbody origRb = _context.gameObject.GetComponent<Rigidbody>();
        Rigidbody cloneRb = _context.Clone.GetComponent<Rigidbody>();

        if (origRb == null || cloneRb == null) return;

        // Calculate portal transformation matrices
        Quaternion src = Quaternion.LookRotation(-fromPortal.transform.forward, fromPortal.transform.up);
        Quaternion dst = Quaternion.LookRotation(toPortal.transform.forward, toPortal.transform.up);
        Quaternion deltaOrigToClone = dst * Quaternion.Inverse(src);
        Quaternion deltaCloneToOrig = src * Quaternion.Inverse(dst);

        // Get current positions
        Vector3 currentOrigPos = _context.transform.position;
        Vector3 currentClonePos = _context.Clone.transform.position;

        // Calculate how much each object moved since last sync
        float origDelta = Vector3.Distance(currentOrigPos, _lastOrigPos);
        float cloneDelta = Vector3.Distance(currentClonePos, _lastClonePos);

        // Calculate velocity changes (indicates external force applied)
        Vector3 origVelocityChange = origRb.linearVelocity - _lastOrigVelocity;
        Vector3 cloneVelocityChange = cloneRb.linearVelocity - _lastCloneVelocity;
        float origVelChangeMag = origVelocityChange.magnitude;
        float cloneVelChangeMag = cloneVelocityChange.magnitude;

        // Determine authority: which object is being interacted with?
        // The one with more velocity change or position delta is authoritative
        bool cloneIsAuthority = (cloneDelta > origDelta + MOVEMENT_THRESHOLD) || 
                                (cloneVelChangeMag > origVelChangeMag + 0.1f);

        if (cloneIsAuthority)
        {
            // Clone was pushed - sync Clone -> Original
            SyncCloneToOriginal(fromPortal, toPortal, deltaCloneToOrig, origRb, cloneRb);
        }
        else
        {
            // Original moved or both moved similarly - sync Original -> Clone
            SyncOriginalToClone(fromPortal, toPortal, deltaOrigToClone, origRb, cloneRb);
        }

        // Store current state for next frame comparison
        _lastOrigPos = _context.transform.position;
        _lastClonePos = _context.Clone.transform.position;
        _lastOrigVelocity = origRb.linearVelocity;
        _lastCloneVelocity = cloneRb.linearVelocity;
    }

    private void SyncOriginalToClone(GameObject fromPortal, GameObject toPortal, 
        Quaternion deltaOrigToClone, Rigidbody origRb, Rigidbody cloneRb)
    {
        // Calculate target clone position from original
        Vector3 localPos = fromPortal.transform.InverseTransformPoint(_context.transform.position);
        Vector3 mirroredLocalPos = new Vector3(-localPos.x, localPos.y, -localPos.z);
        Vector3 targetClonePos = toPortal.transform.TransformPoint(mirroredLocalPos);

        // Calculate target clone rotation from original
        Quaternion targetCloneRot = deltaOrigToClone * _context.transform.rotation;

        // Calculate target clone velocity from original
        Vector3 targetCloneVel = deltaOrigToClone * origRb.linearVelocity;
        Vector3 targetCloneAngVel = deltaOrigToClone * origRb.angularVelocity;

        // Apply to clone
        cloneRb.MovePosition(targetClonePos);
        cloneRb.MoveRotation(targetCloneRot);
        cloneRb.linearVelocity = Vector3.Lerp(cloneRb.linearVelocity, targetCloneVel, VELOCITY_SYNC_STRENGTH);
        cloneRb.angularVelocity = Vector3.Lerp(cloneRb.angularVelocity, targetCloneAngVel, VELOCITY_SYNC_STRENGTH);
    }

    private void SyncCloneToOriginal(GameObject fromPortal, GameObject toPortal,
        Quaternion deltaCloneToOrig, Rigidbody origRb, Rigidbody cloneRb)
    {
        // Calculate target original position from clone
        Vector3 localClonePos = toPortal.transform.InverseTransformPoint(_context.Clone.transform.position);
        Vector3 mirroredLocalClonePos = new Vector3(-localClonePos.x, localClonePos.y, -localClonePos.z);
        Vector3 targetOrigPos = fromPortal.transform.TransformPoint(mirroredLocalClonePos);

        // Calculate target original rotation from clone
        Quaternion targetOrigRot = deltaCloneToOrig * _context.Clone.transform.rotation;

        // Calculate target original velocity from clone
        Vector3 targetOrigVel = deltaCloneToOrig * cloneRb.linearVelocity;
        Vector3 targetOrigAngVel = deltaCloneToOrig * cloneRb.angularVelocity;

        // Apply to original
        origRb.MovePosition(targetOrigPos);
        origRb.MoveRotation(targetOrigRot);
        origRb.linearVelocity = Vector3.Lerp(origRb.linearVelocity, targetOrigVel, VELOCITY_SYNC_STRENGTH);
        origRb.angularVelocity = Vector3.Lerp(origRb.angularVelocity, targetOrigAngVel, VELOCITY_SYNC_STRENGTH);
    }

    private void CreateClone()
    {
        _context.Clone = Object.Instantiate(_context.gameObject);
        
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

        // Calculate position relative to source portal
        Vector3 localPos = fromPortal.transform.InverseTransformPoint(_context.transform.position);

        // Mirror X and Z for the destination (same as PlayerTeleportStrategy)
        Vector3 targetLocalPos = new Vector3(-localPos.x, localPos.y, -localPos.z);
        Vector3 targetPos = toPortal.transform.TransformPoint(targetLocalPos);

        // Calculate rotation
        Quaternion src = Quaternion.LookRotation(-fromPortal.transform.forward, fromPortal.transform.up);
        Quaternion dst = Quaternion.LookRotation(toPortal.transform.forward, toPortal.transform.up);
        Quaternion delta = dst * Quaternion.Inverse(src);

        Quaternion newRotation = delta * _context.transform.rotation;

        _context.Clone.transform.SetPositionAndRotation(targetPos, newRotation);

        // Sync velocities
        Rigidbody origRb = _context.gameObject.GetComponent<Rigidbody>();
        Rigidbody cloneRb = _context.Clone.GetComponent<Rigidbody>();
        if (origRb != null && cloneRb != null)
        {
            cloneRb.linearVelocity = delta * origRb.linearVelocity;
            cloneRb.angularVelocity = delta * origRb.angularVelocity;
        }

        _lastOrigPos = _context.transform.position;
        _lastClonePos = _context.Clone.transform.position;
        if (origRb != null) _lastOrigVelocity = origRb.linearVelocity;
        if (cloneRb != null) _lastCloneVelocity = cloneRb.linearVelocity;
    }

    private void UpdateClonePositionForHeld(GameObject fromPortal, GameObject toPortal)
    {
        if (_context.Clone == null) return;

        // Calculate position relative to source portal
        Vector3 localPos = fromPortal.transform.InverseTransformPoint(_context.transform.position);
        Vector3 mirroredLocalPos = new Vector3(-localPos.x, localPos.y, -localPos.z);
        Vector3 targetClonePos = toPortal.transform.TransformPoint(mirroredLocalPos);

        // Calculate rotation
        Quaternion src = Quaternion.LookRotation(-fromPortal.transform.forward, fromPortal.transform.up);
        Quaternion dst = Quaternion.LookRotation(toPortal.transform.forward, toPortal.transform.up);
        Quaternion delta = dst * Quaternion.Inverse(src);
        Quaternion targetCloneRot = delta * _context.transform.rotation;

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
        if (_context.Clone == null) return;

        // Calculate rotation delta for velocity
        Quaternion src = Quaternion.LookRotation(-fromPortal.transform.forward, fromPortal.transform.up);
        Quaternion dst = Quaternion.LookRotation(toPortal.transform.forward, toPortal.transform.up);
        Quaternion delta = dst * Quaternion.Inverse(src);

        // Transfer velocity to clone
        Rigidbody cloneRb = _context.Clone.GetComponent<Rigidbody>();
        if (cloneRb != null)
        {
            cloneRb.isKinematic = false;
            Rigidbody originalRb = _context.gameObject.GetComponent<Rigidbody>();
            if (originalRb != null)
            {
                cloneRb.linearVelocity = delta * originalRb.linearVelocity;
                cloneRb.angularVelocity = delta * originalRb.angularVelocity;
            }
        }

        if (!isHeld)
        {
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
            }

            // Reset portal zone state before destroying
            _isInPortalZone = false;
            _currentFromPortal = null;
            _currentToPortal = null;

            // Destroy the original, keep the clone
            Object.Destroy(_context.gameObject);
        }
        else
        {
            // If held, just destroy the clone - player teleport will handle everything
            Object.Destroy(_context.Clone);
            _context.Clone = null;
        }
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
}

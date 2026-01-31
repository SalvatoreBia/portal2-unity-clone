using UnityEngine;

public class PropTeleportStrategy : ITeleportStrategy
{
    private readonly TeleportableObject _context;
    
    // Track last position to detect portal plane crossing
    private Vector3 _lastPosition;



    public PropTeleportStrategy(TeleportableObject context)
    {
        _context = context;
        _lastPosition = context.transform.position;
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
             Collider cloneCollider = _context.Clone.GetComponent<Collider>();
             if (cloneCollider != null)
             {
                 Physics.IgnoreCollision(cloneCollider, destWallCollider);
             }
        }

        // Check if held by player
        GameObject root = GetRootParent(_context.gameObject.transform);
        bool isHeld = root.name == "Player";

        // Create clone if not exists
        if (_context.Clone == null)
        {
            CreateClone();
        }

        // Always update clone position while in portal
        if (_context.Clone != null)
        {
            UpdateClonePositionAndRotation(fromPortal, toPortal, isHeld);
        }

        // Calculate crossing detection
        Vector3 localPosNow = fromPortal.transform.InverseTransformPoint(_context.transform.position);
        Vector3 localPosLast = fromPortal.transform.InverseTransformPoint(_lastPosition);

        float currentDot = localPosNow.z;
        float lastDot = localPosLast.z;

        // Teleport when crossing the portal plane (Z goes from positive to negative)
        if (currentDot < 0.0f && lastDot >= 0.0f)
        {
            CompleteTeleport(fromPortal, toPortal, isHeld);
        }
    }

    public void OnPortalExit()
    {
        // Destroy clone when exiting portal without teleporting
        if (_context.Clone != null)
        {
            Object.Destroy(_context.Clone);
            _context.Clone = null;
        }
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

        // Disable colliders on clone initially // FIXED IT SHOULD NOT BE DISABLED
        //Collider mainCollider = _context.Clone.GetComponent<Collider>();
        //if (mainCollider != null) mainCollider.enabled = false;
        
        //Collider[] colliders = _context.Clone.GetComponentsInChildren<Collider>();
        //foreach (Collider col in colliders)
        //{
            //col.enabled = false;
        //}

        // Make clone kinematic until teleport completes
        /* Rigidbody cloneRb = _context.Clone.GetComponent<Rigidbody>();
        if (cloneRb != null)
        {
            cloneRb.isKinematic = true;
        } */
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
    }

    private void UpdateClonePositionAndRotation(GameObject fromPortal, GameObject toPortal, bool isHeld)
    {
        if (_context.Clone == null) return;

        // 1. Calculate ideal Clone position based on Original (Map Original -> Clone)

        // 1. Calculate ideal Clone position based on Original (Map Original -> Clone)
        Vector3 localPos = fromPortal.transform.InverseTransformPoint(_context.transform.position);
        Vector3 mirroredLocalPos = new Vector3(-localPos.x, localPos.y, -localPos.z);
        Vector3 derivClonePos = toPortal.transform.TransformPoint(mirroredLocalPos);

        // 2. Calculate ideal Original position based on Clone (Map Clone -> Original)
        Vector3 localClonePos = toPortal.transform.InverseTransformPoint(_context.Clone.transform.position);
        Vector3 mirroredLocalClonePos = new Vector3(-localClonePos.x, localClonePos.y, -localClonePos.z);
        Vector3 derivOrigPos = fromPortal.transform.TransformPoint(mirroredLocalClonePos);

        // 3. Determine consensus targets
        Vector3 finalOrigPos;
        Vector3 finalClonePos;

        if (isHeld)
        {
            // If held, the Player controls the Original. Clone just obeys.
            finalOrigPos = _context.transform.position; 
            finalClonePos = derivClonePos; 
        }
        else
        {
            // If free, average the positions to dampen physics fighting (Consensus)
            finalOrigPos = Vector3.Lerp(_context.transform.position, derivOrigPos, 0.5f);
            finalClonePos = Vector3.Lerp(_context.Clone.transform.position, derivClonePos, 0.5f);
        }

        // 4. Apply Position (Use MovePosition for physics stability)
        Rigidbody origRb = _context.gameObject.GetComponent<Rigidbody>();
        if (!isHeld && origRb != null && !origRb.isKinematic)
        {
            origRb.MovePosition(finalOrigPos);
        }
        else if (!isHeld)
        {
             _context.transform.position = finalOrigPos;
        }

        Rigidbody cloneRb = _context.Clone.GetComponent<Rigidbody>();
        if (cloneRb != null && !cloneRb.isKinematic)
        {
            cloneRb.MovePosition(finalClonePos);
        }
        else
        {
            _context.Clone.transform.position = finalClonePos;
        }

        // 5. Rotation Logic (Average Slerp)
        Quaternion src = Quaternion.LookRotation(-fromPortal.transform.forward, fromPortal.transform.up);
        Quaternion dst = Quaternion.LookRotation(toPortal.transform.forward, toPortal.transform.up);
        
        Quaternion origRot = _context.transform.rotation;
        Quaternion cloneRot = _context.Clone.transform.rotation;

        // Ideal Clone Rot = Delta * Orig
        Quaternion deltaClone = dst * Quaternion.Inverse(src);
        Quaternion derivCloneRot = deltaClone * origRot;

        // Ideal Orig Rot = Delta' * Clone
        Quaternion deltaOrig = src * Quaternion.Inverse(dst);
        Quaternion derivOrigRot = deltaOrig * cloneRot;

        Quaternion finalOrigRot;
        Quaternion finalCloneRot;

        if (isHeld)
        {
            finalOrigRot = origRot;
            finalCloneRot = derivCloneRot;
        }
        else
        {
            finalOrigRot = Quaternion.Slerp(origRot, derivOrigRot, 0.5f);
            finalCloneRot = Quaternion.Slerp(cloneRot, derivCloneRot, 0.5f);
        }

        if (!isHeld && origRb != null && !origRb.isKinematic) origRb.MoveRotation(finalOrigRot);
        else if (!isHeld) _context.transform.rotation = finalOrigRot;

        if (cloneRb != null && !cloneRb.isKinematic) cloneRb.MoveRotation(finalCloneRot);
        else _context.Clone.transform.rotation = finalCloneRot;
    }

    private void CompleteTeleport(GameObject fromPortal, GameObject toPortal, bool isHeld)
    {
        if (_context.Clone == null) return;

        // Calculate rotation delta for velocity
        Quaternion src = Quaternion.LookRotation(-fromPortal.transform.forward, fromPortal.transform.up);
        Quaternion dst = Quaternion.LookRotation(toPortal.transform.forward, toPortal.transform.up);
        Quaternion delta = dst * Quaternion.Inverse(src);

        // Enable clone colliders // FIXED IT SHOULD NOT BE DISABLED
        //Collider mainCollider = _context.Clone.GetComponent<Collider>();
        //if (mainCollider != null) mainCollider.enabled = true;
        
        //Collider[] colliders = _context.Clone.GetComponentsInChildren<Collider>();
        //foreach (Collider col in colliders)
        //{
        //    col.enabled = true;
        //}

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

using UnityEngine;

public class PropTeleportStrategy : ITeleportStrategy
{
    private readonly TeleportableObject _context;

    public PropTeleportStrategy(TeleportableObject context)
    {
        _context = context;
    }

    public void LateUpdate()
    {
        // Not used for props
    }
    public void OnPortalEnter(GameObject fromPortal, GameObject toPortal)
    {
        // Not used for props
    }

    public void OnPortalStay(GameObject fromPortal, GameObject toPortal)
    {
        // se l'oggetto che sta entrando è il duplicato di un altro, allora
        // non dobbiamo fare niente
        if (_context.gameObject.name.EndsWith("_")) 
        {
             return;
        }
        
        // Add cooldown check
        if (Time.time < _context.GetNextTeleportTime()) return;

        // disattiviamo la collisione col muro dove il portale è piazzato
        Collider wallCollider = GetParentCollider(fromPortal.transform, 1);
        Physics.IgnoreCollision(_context.gameObject.GetComponent<Collider>(), wallCollider);

        // se il player tiene l'oggetto in mano, la logica in TeleportObject deve cambiare
        GameObject root = GetRootParent(_context.gameObject.transform);
        bool isHeld = root.name == "Player";

        Teleport(fromPortal, toPortal, isHeld);
    }

    public void OnPortalExit()
    {
        Rigidbody rb = _context.gameObject.GetComponent<Rigidbody>();
        if (rb != null)
        {
            // Old code:
            /*
            var tuple = _duplicated.Find(p => p.Item1 == other.gameObject);
            if (tuple != default)
            {
                GameObject clone = tuple.Item2;
                _duplicated.Remove(tuple);
                Destroy(clone);
            }
            */
            // New adaptation:
            if (_context.Clone != null)
            {
                Object.Destroy(_context.Clone);
                _context.Clone = null;
            }
        }
    }

    // Removed UpdateClone as it is not present in the old logic (it was all in Teleport/OnTriggerStay)

    Collider GetParentCollider(Transform t, int levels)
    {
        for (int i = 0; i < levels; i++)
        {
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

    private void Teleport(GameObject fromPortal, GameObject toPortal, bool isHeld)
    {
        // Old logic adaptation using _context.Clone instead of _duplicated list
        
        if (_context.Clone == null)
        {
            _context.Clone = Object.Instantiate(_context.gameObject);
            if (_context.gameObject.name.EndsWith("_"))
            {
                _context.gameObject.name = _context.gameObject.name.Remove(_context.gameObject.name.Length - 1);
            }
            _context.Clone.name = _context.gameObject.name + "_";

            // Disable colliders on clone initially
            _context.Clone.GetComponent<Collider>().enabled = false;
            Collider[] colliders = _context.Clone.GetComponentsInChildren<Collider>();
            foreach (Collider col in colliders)
            {
                col.enabled = false;
            }
        }

        Vector3 localPosition = fromPortal.transform.InverseTransformPoint(_context.gameObject.transform.position);

        Quaternion src = Quaternion.LookRotation(-fromPortal.transform.forward, fromPortal.transform.up);
        Quaternion dst = Quaternion.LookRotation(toPortal.transform.forward, toPortal.transform.up);
        Quaternion delta = dst * Quaternion.Inverse(src);

        Vector3 transformedLocalPos = new Vector3(
            -localPosition.x,
            localPosition.y,
            -localPosition.z
        );

        Vector3 newPos = toPortal.transform.TransformPoint(transformedLocalPos);
        Quaternion newRotation = delta * _context.gameObject.transform.rotation;

        _context.Clone.transform.SetPositionAndRotation(newPos, newRotation);

        // Crossing the portal plane
        if (localPosition.z < 0f && _context.Clone != null)
        {
            // Enable clone colliders
            _context.Clone.GetComponent<Collider>().enabled = true;
            Collider[] colliders = _context.Clone.GetComponentsInChildren<Collider>();
            foreach (Collider col in colliders)
            {
                col.enabled = true;
            }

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
                _context.gameObject.TryGetComponent(out CompanionCube cube);
                if (cube != null)
                {
                    CubeDropper gen = cube.GetCubeGenerator();
                    if (gen != null)
                    {
                        CompanionCube cloneCube = _context.Clone.GetComponent<CompanionCube>();
                        cloneCube.SetCubeGenerator(gen);

                        gen.UpdateCubeReference(cloneCube);
                    }
                }
            
                // Restore name (remove "_") so it can be teleported again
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

                // The critical part: Destroy the ORIGINAL and keep the CLONE.
                // But wait, if we destroy the original, this Strategy instance (attached to original) might die too?
                // The Strategy is a C# class instance held by the MonoBehaviour `TeleportableObject`.
                // If `_context.gameObject` is destroyed, the `TeleportableObject` component is destroyed.
                // So this code stops running immediately after Destroy?
                // `Destroy` is not immediate, it happens at end of frame.
                // But we need to ensure the Clone survives and works.
                // The Clone has its own `TeleportableObject` component (since we Instantiated it).
                
                Object.Destroy(_context.gameObject);
                
                // We don't need to nullify _context.Clone because the context is being destroyed.
            }
        }
    }
}

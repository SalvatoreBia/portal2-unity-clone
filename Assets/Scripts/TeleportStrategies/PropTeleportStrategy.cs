using UnityEngine;

public class PropTeleportStrategy : ITeleportStrategy
{
    private readonly TeleportableObject _context;
    private GameObject _lastEnteredPortal;

    public PropTeleportStrategy(TeleportableObject context)
    {
        _context = context;
    }

    public void LateUpdate()
    {
        // Not used for props
    }
    public void OnPortalEnter()
    {
        // Not used for props
    }

    public void OnPortalStay(GameObject fromPortal, GameObject toPortal)
    {
        // se l'oggetto che sta entrando è il duplicato di un altro, allora
        // non dobbiamo fare niente
        if (_context.Clone != null) return;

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
            if (_context.Clone != null)
            {
                _context.Clone = null;
            }
        }
    }

    private void UpdateClone(GameObject fromPortal, GameObject toPortal)
    {
        if (_context.Clone == null) return;

        Vector3 localPosition = fromPortal.transform.InverseTransformPoint(_context.transform.position);

        Quaternion src = Quaternion.LookRotation(-fromPortal.transform.forward, fromPortal.transform.up);
        Quaternion dst = Quaternion.LookRotation(toPortal.transform.forward, toPortal.transform.up);
        Quaternion delta = dst * Quaternion.Inverse(src);

        Vector3 transformedLocalPos = new Vector3(
            -localPosition.x,
            localPosition.y,
            -localPosition.z
        );

        Vector3 newPos = toPortal.transform.TransformPoint(transformedLocalPos);
        Quaternion newRotation = delta * _context.transform.rotation;

        _context.Clone.transform.SetPositionAndRotation(newPos, newRotation);
    }

    private void Teleport(GameObject fromPortal, GameObject toPortal)
    {
        if (_context.Clone == null) return;

        Quaternion src = Quaternion.LookRotation(-fromPortal.transform.forward, fromPortal.transform.up);
        Quaternion dst = Quaternion.LookRotation(toPortal.transform.forward, toPortal.transform.up);
        Quaternion delta = dst * Quaternion.Inverse(src);

        // Calculate new position and rotation for the original object
        // We can use the clone's current position/rotation since it's already updated in UpdateClone
        Vector3 newPos = _context.Clone.transform.position;
        Quaternion newRot = _context.Clone.transform.rotation;

        // Move the original object
        _context.transform.SetPositionAndRotation(newPos, newRot);

        // Update physics
        Rigidbody originalRb = _context.GetComponent<Rigidbody>();
        if (originalRb != null)
        {
            originalRb.linearVelocity = delta * originalRb.linearVelocity;
            originalRb.angularVelocity = delta * originalRb.angularVelocity;
        }

        // Destroy the clone as we have teleported
        Object.Destroy(_context.Clone);
        _context.Clone = null;

        // Reset cooldown on the other portal to prevent immediate re-teleportation
        _context.SetCooldown();
        
        // We don't need to handle CompanionCube specific logic for references 
        // because we kept the original object, so references remain valid.
    }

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

        if (_context.Clone == null)
        {
            _context.Clone = Object.Instantiate(_context.gameObject);
            if (_context.gameObject.name.EndsWith("_"))
            {
                _context.gameObject.name = _context.gameObject.name.Remove(_context.gameObject.name.Length - 1);
            }
            _context.Clone.name = _context.gameObject.name + "_";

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

        if (localPosition.z < 0f && _context.Clone == null)
        {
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
            
                Object.Destroy(_context.gameObject);
            }
        }
    }
}

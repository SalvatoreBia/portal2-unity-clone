using UnityEngine;
using Unity.VisualScripting;
using System.Collections.Generic;
using System.Collections;

public class PortalTeleport : MonoBehaviour
{
    [SerializeField] private float _teleportCooldown = 0.1f;
    [SerializeField] private float _teleportGraceDistance = 0.3f;

    private float _nextTeleportTime = 0f;
    private PortalLogic _portalLogic;
    private GameObject _parentPortal;

    private GameObject _player;
    private Vector3 _lastPlayerPosition;

    static private List<(GameObject, GameObject)> _duplicated = new();

    private Vector3 _oldLinearVelocity;
    private Vector3 _oldAngularVelocity;

    void Start()
    {
        _parentPortal = transform.root.gameObject;
        _portalLogic = GetComponentInParent<PortalLogic>();

        if (_portalLogic == null)
        {
            Debug.LogError("PortalTeleport: Cannot find PortalLogic component in parents!", this);
            enabled = false;
        }
    }

    void LateUpdate()
    {
        if (_player == null) return;
        _lastPlayerPosition = _player.transform.position;
    }

    void OnTriggerStay(Collider other)
    {
        if (Time.time < _nextTeleportTime) return;
        Debug.Log(other.name);
        if (!_portalLogic.IsActive()) return;
        if (other.gameObject.GetComponent<Rigidbody>() == null) return;

        if (other.gameObject == _player)
        {
            Vector3 localPosNow = transform.InverseTransformPoint(_player.transform.position);
            Vector3 localPosLast = transform.InverseTransformPoint(_lastPlayerPosition);

            float currentPlayerDot = localPosNow.z;
            float lastPlayerDot = localPosLast.z;

            if (currentPlayerDot < _teleportGraceDistance && lastPlayerDot >= _teleportGraceDistance)
            {
                GameObject otherPortal = _portalLogic.GetOtherPortal();
                if (otherPortal == null) return;

                Rigidbody rb = _player.GetComponent<Rigidbody>();
                _oldLinearVelocity = rb.linearVelocity;
                _oldAngularVelocity = rb.angularVelocity;

                // StartCoroutine(Teleport(_player, otherPortal));
                Teleport(_player, otherPortal);

                PortalTeleport otherPortalTeleporter = otherPortal.GetComponentInChildren<PortalTeleport>();
                if (otherPortalTeleporter != null)
                {
                    otherPortalTeleporter.SetCooldown();
                }
            }
        }
        else
        {
            // se l'oggetto che sta entrando è il duplicato di un altro, allora
            // non dobbiamo fare niente
            var isAlreadyDup = _duplicated.Find(p => p.Item2 == other.gameObject);
            if (isAlreadyDup != default) return;

            // disattiviamo la collisione col muro dove il portale è piazzato
            Collider wallCollider = GetParentCollider(_portalLogic.gameObject.transform, 1);
            Physics.IgnoreCollision(other.gameObject.GetComponent<Collider>(), wallCollider);

            // se il player tiene l'oggetto in mano, la logica in TeleportObject deve cambiare
            GameObject root = GetRootParent(other.gameObject.transform);
            bool isHeld = root.name == "Player";

            TeleportObject(other.gameObject, _portalLogic.GetOtherPortal(), isHeld);
        }
    }

    void OnTriggerExit(Collider other)
    {
        Rigidbody rb = other.gameObject.GetComponent<Rigidbody>();
        if (other.gameObject != _player && rb != null)
        {
            var tuple = _duplicated.Find(p => p.Item1 == other.gameObject);
            if (tuple != default)
            {
                GameObject clone = tuple.Item2;
                _duplicated.Remove(tuple);

                Destroy(clone);
            }
        }
    }

    private void TeleportObject(GameObject objectToTeleport, GameObject toPortal, bool isHeld)
    {
        var exists = _duplicated.Find(p => p.Item1 == objectToTeleport);

        GameObject clone;

        // creiamo il duplicato se non esiste
        if (exists == default)
        {
            clone = Instantiate(objectToTeleport);
            if (objectToTeleport.name.EndsWith("_"))
            {
                objectToTeleport.name = objectToTeleport.name.Remove(objectToTeleport.name.Length - 1);
            }
            clone.name = objectToTeleport.name + "_";


            clone.GetComponent<Collider>().enabled = false;
            Collider[] colliders = clone.GetComponentsInChildren<Collider>();
            foreach (Collider col in colliders)
            {
                col.enabled = false;
            }

            _duplicated.Add((objectToTeleport, clone));
        }
        else
        {
            clone = exists.Item2;
        }

        GameObject fromPortal = _portalLogic.gameObject;
        Vector3 localPosition = fromPortal.transform.InverseTransformPoint(objectToTeleport.transform.position);

        Quaternion src = Quaternion.LookRotation(-fromPortal.transform.forward, fromPortal.transform.up);
        Quaternion dst = Quaternion.LookRotation(toPortal.transform.forward, toPortal.transform.up);
        Quaternion delta = dst * Quaternion.Inverse(src);

        Vector3 transformedLocalPos = new Vector3(
            -localPosition.x,
            localPosition.y,
            -localPosition.z
        );

        Vector3 newPos = toPortal.transform.TransformPoint(transformedLocalPos);
        Quaternion newRotation = delta * objectToTeleport.transform.rotation;

        clone.transform.SetPositionAndRotation(newPos, newRotation);

        if (localPosition.z < 0f && exists != default)
        {
            clone.GetComponent<Collider>().enabled = true;
            Collider[] colliders = clone.GetComponentsInChildren<Collider>();
            foreach (Collider col in colliders)
            {
                col.enabled = true;
            }

            Rigidbody cloneRb = clone.GetComponent<Rigidbody>();
            if (cloneRb != null)
            {
                cloneRb.isKinematic = false;
                Rigidbody originalRb = objectToTeleport.GetComponent<Rigidbody>();
                if (originalRb != null)
                {
                    cloneRb.linearVelocity = delta * originalRb.linearVelocity;
                    cloneRb.angularVelocity = delta * originalRb.angularVelocity;
                }
            }

            if (!isHeld)
            {
                objectToTeleport.TryGetComponent(out CompanionCube cube);
                if (cube != null)
                {
                    CubeDropper gen = cube.GetCubeGenerator();
                    if (gen != null)
                    {
                        CompanionCube cloneCube = clone.GetComponent<CompanionCube>();
                        cloneCube.SetCubeGenerator(gen);

                        gen.UpdateCubeReference(cloneCube);
                    }
                }

                Destroy(objectToTeleport);
                _duplicated.Remove(exists);
            }
        }
    }

    private void Teleport(GameObject player, GameObject dest)
    {
        GameObject src = _portalLogic.gameObject;
        Rigidbody rb = player.GetComponent<Rigidbody>();

        FPSInput input = _player.GetComponent<FPSInput>();
        GameObject held = input.GetHeldObject();
        if (held != null)
        {
            var exists = _duplicated.Find(p => p.Item1 == held);
            if (exists != default)
            {
                GameObject clone = exists.Item2;
                _duplicated.Remove(exists);
                Destroy(clone);
            }
        }

        Transform cameraTransform = null;
        MouseLook cameraMouseLook = null;
        Quaternion cameraWorldRotation = Quaternion.identity;

        Camera playerCamera = player.GetComponentInChildren<Camera>();
        if (playerCamera != null)
        {
            cameraTransform = playerCamera.transform;
            cameraWorldRotation = cameraTransform.rotation;
            cameraMouseLook = playerCamera.GetComponent<MouseLook>();
        }

        Quaternion srcFullRotation = src.transform.rotation;
        Quaternion destFullRotation = dest.transform.rotation;
        Quaternion portalDelta = destFullRotation * Quaternion.AngleAxis(180f, dest.transform.up) * Quaternion.Inverse(srcFullRotation);

        bool forceUpwardExit = cameraTransform != null && ShouldFlipCameraUp(src.transform, dest.transform, cameraWorldRotation);
        bool forceDownwardExit = !forceUpwardExit && cameraTransform != null && ShouldFlipCameraDown(src.transform, dest.transform, cameraWorldRotation);

        float srcY = src.transform.eulerAngles.y;
        float destY = dest.transform.eulerAngles.y;
        float playerY = player.transform.eulerAngles.y;

        Quaternion srcRotation = Quaternion.Euler(0, srcY, 0);
        Quaternion destRotation = Quaternion.Euler(0, destY, 0);

        Quaternion rotDifference = destRotation * Quaternion.Inverse(srcRotation);

        Quaternion destFlip = Quaternion.Euler(0, 180, 0);

        Quaternion playerRotationY = Quaternion.Euler(0, playerY, 0);

        Quaternion finalRot = rotDifference * playerRotationY * destFlip;
        finalRot = Quaternion.Euler(0f, finalRot.eulerAngles.y, 0f);

        Vector3 targetPosition = src.transform.InverseTransformPoint(player.transform.position);

        const float exitOffset = 0.05f;
        targetPosition = new Vector3(
            -targetPosition.x,
            targetPosition.y,
            exitOffset
        );

        targetPosition = dest.transform.TransformPoint(targetPosition);

        player.transform.SetPositionAndRotation(targetPosition, finalRot);
        Physics.SyncTransforms();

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
                player.transform.rotation = yawOnly;
                Physics.SyncTransforms();
            }
            else
            {
                Vector3 fallback = Vector3.ProjectOnPlane(player.transform.forward, Vector3.up);
                if (fallback.sqrMagnitude > 1e-4f)
                {
                    fallback.Normalize();
                    float bodyYaw = Mathf.Atan2(fallback.x, fallback.z) * Mathf.Rad2Deg;
                    Quaternion yawOnly = Quaternion.Euler(0f, bodyYaw, 0f);
                    player.transform.rotation = yawOnly;
                    Physics.SyncTransforms();
                }
            }

            Quaternion desiredCameraLocalRotation = Quaternion.Inverse(player.transform.rotation) * desiredCameraWorldRotation;
            Vector3 desiredLocalEuler = desiredCameraLocalRotation.eulerAngles;
            float pitch = NormalizeAngle(desiredLocalEuler.x);
            if (overridePitch)
            {
                pitch = pitchOverride;
            }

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

        Quaternion velocityRotation = portalDelta;
        Vector3 newVelocity = velocityRotation * _oldLinearVelocity;

        float speed = newVelocity.magnitude;
        if (speed < 2.0f)
        {
            Vector3 pushForward = dest.transform.forward * 2.0f;
            pushForward.y = newVelocity.y;
            newVelocity = pushForward;
        }

        rb.linearVelocity = newVelocity;
        rb.angularVelocity = velocityRotation * _oldAngularVelocity;

        Vector3 destPortalForward = dest.transform.forward;
        float upDot = Vector3.Dot(destPortalForward, Vector3.up);

        if (upDot > 0.7f)
        {
            float currentUpwardSpeed = rb.linearVelocity.y;

            if (currentUpwardSpeed < 0.5f && _oldLinearVelocity.magnitude > 3.0f)
            {
                Vector3 adjustedVelocity = rb.linearVelocity;
                adjustedVelocity.y = Mathf.Max(currentUpwardSpeed, 10f);
                rb.linearVelocity = adjustedVelocity;
            }
        }
    }

    private bool ShouldFlipCameraUp(Transform srcPortal, Transform destPortal, Quaternion cameraWorldRotation)
    {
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

    private static float NormalizeAngle(float angle)
    {
        return Mathf.DeltaAngle(0f, angle);
    }

    public void SetPlayer(GameObject obj)
    {
        _player = obj;
        if (obj != null)
        {
            _lastPlayerPosition = obj.transform.position;
        }
    }

    public void SetCooldown()
    {
        _nextTeleportTime = Time.time + _teleportCooldown;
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
}
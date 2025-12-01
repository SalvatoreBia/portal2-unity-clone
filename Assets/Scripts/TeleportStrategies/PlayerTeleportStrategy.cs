using UnityEngine;

public class PlayerTeleportStrategy : ITeleportStrategy
{
    private readonly TeleportableObject _context;
    private readonly float _teleportGraceDistance;
    
    private Vector3 _lastPosition;
    private Vector3 _oldLinearVelocity;
    private Vector3 _oldAngularVelocity;

    public PlayerTeleportStrategy(TeleportableObject context, float graceDistance)
    {
        _context = context;
        _teleportGraceDistance = graceDistance;
    }

    public void LateUpdate()
    {
        _lastPosition = _context.transform.position;
        // Debug.Log($"[LateUpdate] Frame: {Time.frameCount}, LastPos updated to: {_lastPosition}");
    }

    public void OnPortalEnter()
    {
        // No specific cleanup for player
    }

    public void OnPortalExit()
    {
        // No specific cleanup for player
    }

    public void OnPortalStay(GameObject fromPortal, GameObject toPortal)
    {
        // Debug.Log(_context.GetNextTeleportTime());
        if (Time.time < _context.GetNextTeleportTime()) return;
        Vector3 localPosNow = fromPortal.transform.InverseTransformPoint(_context.transform.position);
        Vector3 localPosLast = fromPortal.transform.InverseTransformPoint(_lastPosition);

        float currentPlayerDot = localPosNow.z;
        float lastPlayerDot = localPosLast.z;

        Debug.Log($"[OnPortalStay] Frame: {Time.frameCount}, CurrentDot: {currentPlayerDot}, LastDot: {lastPlayerDot}, Grace: {_teleportGraceDistance}");
        Debug.Log($"first: {currentPlayerDot < _teleportGraceDistance}, second: {lastPlayerDot >= _teleportGraceDistance}");
        
        if (currentPlayerDot < _teleportGraceDistance && lastPlayerDot >= _teleportGraceDistance)
        {
            Debug.Log("Teleporting");
            Rigidbody rb = _context.GetComponent<Rigidbody>();
            _oldLinearVelocity = rb.linearVelocity;
            _oldAngularVelocity = rb.angularVelocity;

            Teleport(fromPortal, toPortal);

            Debug.Log("Calling");
            _context.SetCooldown();
        }
    }

    private void Teleport(GameObject fromPortal, GameObject toPortal)
    {
        Rigidbody rb = _context.GetComponent<Rigidbody>();

        FPSInput input = _context.GetComponent<FPSInput>();
        GameObject held = input.GetHeldObject();
        if (held != null)
        {
            if (held.GetComponent<TeleportableObject>().Clone != null)
            {
                held.GetComponent<TeleportableObject>().Clone = null;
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

        Quaternion srcFullRotation = fromPortal.transform.rotation;
        Quaternion destFullRotation = toPortal.transform.rotation;
        Quaternion portalDelta = destFullRotation * Quaternion.AngleAxis(180f, toPortal.transform.up) * Quaternion.Inverse(srcFullRotation);

        bool forceUpwardExit = cameraTransform != null && ShouldFlipCameraUp(fromPortal.transform, toPortal.transform, cameraWorldRotation);
        bool forceDownwardExit = !forceUpwardExit && cameraTransform != null && ShouldFlipCameraDown(fromPortal.transform, toPortal.transform, cameraWorldRotation);

        float srcY = fromPortal.transform.eulerAngles.y;
        float destY = toPortal.transform.eulerAngles.y;
        float playerY = _context.transform.eulerAngles.y;

        Quaternion srcRotation = Quaternion.Euler(0, srcY, 0);
        Quaternion destRotation = Quaternion.Euler(0, destY, 0);

        Quaternion rotDifference = destRotation * Quaternion.Inverse(srcRotation);

        Quaternion destFlip = Quaternion.Euler(0, 180, 0);

        Quaternion playerRotationY = Quaternion.Euler(0, playerY, 0);

        Quaternion finalRot = rotDifference * playerRotationY * destFlip;
        finalRot = Quaternion.Euler(0f, finalRot.eulerAngles.y, 0f);

        Vector3 targetPosition = fromPortal.transform.InverseTransformPoint(_context.gameObject.transform.position);

        const float exitOffset = 0.05f;
        targetPosition = new Vector3(
            -targetPosition.x,
            targetPosition.y,
            exitOffset
        );

        targetPosition = toPortal.transform.TransformPoint(targetPosition);

        _context.transform.SetPositionAndRotation(targetPosition, finalRot);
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
            Vector3 pushForward = toPortal.transform.forward * 2.0f;
            pushForward.y = newVelocity.y;
            newVelocity = pushForward;
        }

        rb.linearVelocity = newVelocity;
        rb.angularVelocity = velocityRotation * _oldAngularVelocity;

        Vector3 destPortalForward = toPortal.transform.forward;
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

}

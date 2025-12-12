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

    private static List<(GameObject, GameObject)> _duplicated = new();

    public PlayerTeleportStrategy(TeleportableObject context, float graceDistance)
    {
        _context = context;
        _teleportGraceDistance = graceDistance;
    }

    public void LateUpdate()
    {
        _lastPosition = _context.transform.position;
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
        if (toPortal == null) return;
        if (Time.time < _context.GetNextTeleportTime()) return;

        Vector3 localPosNow = fromPortal.transform.InverseTransformPoint(_context.transform.position);
        Vector3 localPosLast = fromPortal.transform.InverseTransformPoint(_lastPosition);

        float currentPlayerDot = localPosNow.z;
        float lastPlayerDot = localPosLast.z;
        
        // Teleport when crossing the portal plane (Z=0)
        // We use 0.0f instead of a grace distance to ensure we capture the crossing exactly within the trigger volume.
        if (currentPlayerDot < 0.0f && lastPlayerDot >= 0.0f)
        {
            Rigidbody rb = _context.GetComponent<Rigidbody>();
            _oldLinearVelocity = rb.linearVelocity;
            _oldAngularVelocity = rb.angularVelocity;

            Teleport(fromPortal, toPortal);

            // Notify the other portal's logic about the cooldown
            // The old logic used GetComponentInChildren<PortalTeleport>(), but now it should be part of the context or manager
            // We can just rely on the propagated cooldown if we had access to the other portal's strategy, 
            // but the old code did: otherPortalTeleporter.SetCooldown();
            
            // To maintain parity, we should try to find if there is a way to set cooldown on the destination.
            // However, in the new architecture, the 'Teleport strategies' are on the moving objects, not the portals.
            // So setting cooldown on the *other* portal was likely to prevent the *other* portal from teleporting us BACK immediately.
            // But since the logic is now on the Player, the Player's cooldown handles it.
            // The old code:
            // PortalTeleport otherPortalTeleporter = otherPortal.GetComponentInChildren<PortalTeleport>();
            // if (otherPortalTeleporter != null) otherPortalTeleporter.SetCooldown();
            
            // Wait, if the strategy is on the PLAYER, then the PortalTeleport script on the portal is GONE?
            // The user said: "Modify all the files that you think are necessary".
            // If the PortalTeleport script is gone, then the trigger logic must be somewhere else calling this Strategy.
            // The `PortalTeleport` script we saw in `Assets/Scripts/PortalTeleport.cs` calls `to.OnPortalStay`.
            // So there IS a `PortalTeleport` on the portal.
            
            // We should try to get that component from the destination portal too to be safe, but 
            // the `PortalTeleport` in the NEW code (the one we read first) doesn't seem to have `SetCooldown`.
            // Let's check `Assets/Scripts/PortalTeleport.cs` again? 
            // It has NO `SetCooldown`. The `TeleportableObject` has it.
            // So we simply set cooldown on the context (the player).
            
            _context.SetCooldown();
        }
    }

    private void Teleport(GameObject fromPortal, GameObject toPortal)
    {
        Rigidbody rb = _context.GetComponent<Rigidbody>();

        FPSInput input = _context.GetComponent<FPSInput>();
        GameObject held = input.GetHeldObject();
        // Handle held object duplication cleanup (from old logic)
        // ensure we access the shared static list if we want to share state, 
        // BUT wait, PropTeleportStrategy handles props. 
        // The old code had a static list `_duplicated` in PortalTeleport.
        // If we want to support that, we might need a shared place for this list.
        // However, for now, let's just stick to the Player logic primarily.
        
        // The old code for player teleport removed the held object clone:
        /*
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
        */
        // If we want to support this, we need that list. 
        // But `PropTeleportStrategy` seems to use `_context.Clone` instead of a static list in the broken version.
        // The old version used a static list. The user wants the OLD logic.
        // So I should probably restore the static list approach OR adapt the old logic to the new `_context.Clone` approach if possible.
        // BUT the user specifically said "replacing the teleport logic... with the one in the old one".
        // The failed "broken" attempt tried to use `_context.Clone`.
        // So I should probably try to respect the OLD static list logic if I can, OR see if `TeleportableObject` has a clone field I can use.
        // `TeleportableObject` has `public GameObject Clone { get; set; }`.
        // So I can use that instead of the static list! That is cleaner.
        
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

        Quaternion srcFullRotation = fromPortal.transform.rotation;
        Quaternion destFullRotation = toPortal.transform.rotation;
        // Old logic: Quaternion.AngleAxis(180f, dest.transform.up)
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

        Vector3 targetPosition = fromPortal.transform.InverseTransformPoint(_context.transform.position);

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

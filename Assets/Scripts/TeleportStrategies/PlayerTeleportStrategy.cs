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

    // Fix: Infinite loop detection
    private float _lastTeleportTime = -100f;
    private int _rapidTeleportCount = 0;

    private GameObject _phantom;
    
    // Portal tracking for LateUpdate sync
    private GameObject _currentFromPortal;
    private GameObject _currentToPortal;
    private bool _isInPortalZone;
    
    // Fix: Cooldown to prevent teleport loops
    private float _teleportCooldownTime = 0f;
    private const float TELEPORT_COOLDOWN = 0.15f; 

    private Animator _phantomAnimator;
    private Animator _playerAnimator;

    private Coroutine _cameraLerpRoutine;
    private const float FLOOR_PORTAL_DOT_THRESHOLD = 0.85f;
    private const float FLOOR_CAMERA_LERP_TIME = 0.35f;
    private const float DEFAULT_CAMERA_LERP_TIME = 0.25f;
    private const float MIN_FLOOR_EXIT_SPEED = 3.0f;

    private readonly SoundSource _teleportSound;

    public PlayerTeleportStrategy(TeleportableObject context, float graceDistance, SoundSource teleportSound)
    {
        _context = context;
        _teleportGraceDistance = graceDistance;
        _teleportSound = teleportSound;
    }

    public void FixedUpdate()
    {
        // Player physics is handled by CharacterController, no sync needed
    }

    public void LateUpdate()
    {
        // Sync Phantom visual position every frame if we are in the portal zone
        if (_isInPortalZone && _phantom != null && _currentFromPortal != null && _currentToPortal != null)
        {
            UpdatePhantom(_currentFromPortal, _currentToPortal);
            
            // Fix: Visual Flash Prevention
            // Check if we are behind the portal before rendering to avoid seeing the wall
            // Cooldown check removed to prevent visual lag (seeing behind wall). 
            // Loop prevention is now handled by the "Nudge" strategy in Teleport().
            // if (Time.time >= _teleportCooldownTime)
            {
                 Vector3 localPos = _currentFromPortal.transform.InverseTransformPoint(_context.transform.position);
                 if (localPos.z < -0.01f) // Slightly behind
                 {
                     Rigidbody rb = _context.GetComponent<Rigidbody>();
                     _oldLinearVelocity = rb.linearVelocity;
                     _oldAngularVelocity = rb.angularVelocity;

                     Debug.Log(
                         "[PlayerTeleportStrategy] Portal enter (Late) src=" + _currentFromPortal.name +
                         " dest=" + _currentToPortal.name +
                         " vel=" + _oldLinearVelocity +
                         " speed=" + _oldLinearVelocity.magnitude +
                         " time=" + Time.time);
                     
                     PerformTeleport(_currentFromPortal, _currentToPortal);
                 }
            }
        }
        
        // Updated at the end of the frame for accurate delta calculation
        _lastPosition = _context.transform.position;
    }

    public void OnPortalEnter(GameObject fromPortal, GameObject toPortal)
    {
        if (toPortal != null)
        {
            UpdatePhantom(fromPortal, toPortal);
            
            _currentFromPortal = fromPortal;
            _currentToPortal = toPortal;
            _isInPortalZone = true;
        }
    }

    public void OnPortalExit()
    {
        _isInPortalZone = false;
        _currentFromPortal = null;
        _currentToPortal = null;

        if (_phantom != null)
        {
            _phantom.SetActive(false);
            Object.Destroy(_phantom);
            _phantom = null;
            _phantomAnimator = null;
        }
    }

    public void OnPortalStay(GameObject fromPortal, GameObject toPortal)
    {
        if (toPortal == null) return;
        
        // Fix: Check cooldown
        // if (Time.time < _teleportCooldownTime) return;

        UpdatePhantom(fromPortal, toPortal);
        
        _currentFromPortal = fromPortal;
        _currentToPortal = toPortal;
        _isInPortalZone = true;

        Vector3 localPosNow = fromPortal.transform.InverseTransformPoint(_context.transform.position);
        Vector3 localPosLast = fromPortal.transform.InverseTransformPoint(_lastPosition);

        float currentPlayerDot = localPosNow.z;
        float lastPlayerDot = localPosLast.z;
        
        // Teleport when crossing the portal plane (Z=0) from positive to negative
        bool crossedPlane = (currentPlayerDot < 0.0f && lastPlayerDot >= 0.0f);
        
        // Fix: Use POSITION DELTA for movement direction check instead of rigidbody velocity.
        // This solves the "Rapid A/D" issue where physics velocity might be reversed.
        Vector3 positionDelta = _context.transform.position - _lastPosition;
        Vector3 localDelta = fromPortal.transform.InverseTransformDirection(positionDelta);
        bool movingThroughPortal = localDelta.z < -0.001f;
        
        // Permetti teleport anche se la velocità è bassa ma abbiamo chiaramente attraversato
        bool clearCrossing = (currentPlayerDot < -0.05f && lastPlayerDot >= 0.0f);
        
        if (crossedPlane && (movingThroughPortal || clearCrossing))
        {
            Rigidbody rb = _context.GetComponent<Rigidbody>();
            _oldLinearVelocity = rb.linearVelocity;
            _oldAngularVelocity = rb.angularVelocity;

            Debug.Log(
                "[PlayerTeleportStrategy] Portal enter (Stay) src=" + fromPortal.name +
                " dest=" + toPortal.name +
                " vel=" + _oldLinearVelocity +
                " speed=" + _oldLinearVelocity.magnitude +
                " time=" + Time.time);

            PerformTeleport(fromPortal, toPortal);
        }
    }

    public bool IsOnPortalSurface()
    {
        return _isInPortalZone;
    }
    
    private void PerformTeleport(GameObject fromPortal, GameObject toPortal)
    {
        Teleport(fromPortal, toPortal);
        
        _teleportSound?.PlayOneShot();

        // Fix: Set cooldown and update state immediately
        _teleportCooldownTime = Time.time + TELEPORT_COOLDOWN;
        _lastPosition = _context.transform.position;
        OnPortalEnter(toPortal, fromPortal);
    }

    private void Teleport(GameObject fromPortal, GameObject toPortal)
    {
        Debug.Log("[PlayerTeleportStrategy] Teleporting player from " + fromPortal.name + " to " + toPortal.name);
        if (_phantom != null)
        {
            _phantom.SetActive(false);
            Object.Destroy(_phantom);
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

        Quaternion srcFullRotation = fromPortal.transform.rotation;
        Quaternion destFullRotation = toPortal.transform.rotation;
        // Old logic: Quaternion.AngleAxis(180f, dest.transform.up)
        Quaternion portalDelta = destFullRotation * Quaternion.AngleAxis(180f, toPortal.transform.up) * Quaternion.Inverse(srcFullRotation);

        bool floorLerp = cameraTransform != null && ShouldLerpToFloor(fromPortal.transform, toPortal.transform);

        bool forceUpwardExit = false;
        bool forceDownwardExit = false;
        if (!floorLerp && cameraTransform != null)
        {
            forceUpwardExit = ShouldFlipCameraUp(fromPortal.transform, toPortal.transform, cameraWorldRotation);
            forceDownwardExit = !forceUpwardExit && ShouldFlipCameraDown(fromPortal.transform, toPortal.transform, cameraWorldRotation);
        }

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

        const float defaultExitOffset = 0.05f;
        float exitOffset = defaultExitOffset;

        // Fix: Infinite loop detection
        // Used a counter to avoid false positives (e.g. just standing in the portal).
        // Only trigger "nudge" if we teleport rapidly multiple times in a row.
        float timeDelta = Time.time - _lastTeleportTime;
        if (timeDelta < 0.05f)
        {
            _rapidTeleportCount++;
        }
        else
        {
            _rapidTeleportCount = 0;
        }

        if (_rapidTeleportCount > 2)
        {
             exitOffset = 0.1f; // Reduced from 0.2f (less aggressive)
             Debug.LogWarning("[PlayerTeleportStrategy] Infinite loop detected! Nudging player out.");
        }
        _lastTeleportTime = Time.time;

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

            Debug.Log(
                "[PlayerTeleportStrategy] Camera lerp decision: " +
                "floorLerp=" + floorLerp + ", " +
                "forceUp=" + forceUpwardExit + ", " +
                "forceDown=" + forceDownwardExit + ", " +
                "src=" + fromPortal.name + ", dest=" + toPortal.name);

            if (cameraMouseLook != null)
            {
                float targetPitch = floorLerp ? 0f : pitch;
                float duration = floorLerp ? FLOOR_CAMERA_LERP_TIME : DEFAULT_CAMERA_LERP_TIME;
                Debug.Log("[PlayerTeleportStrategy] Camera lerp start (MouseLook): targetPitch=" + targetPitch + ", duration=" + duration);
                StartCameraPitchLerp(cameraTransform, cameraMouseLook, targetPitch, duration);
            }
            else
            {
                float targetPitch = floorLerp ? 0f : pitch;
                float duration = floorLerp ? FLOOR_CAMERA_LERP_TIME : DEFAULT_CAMERA_LERP_TIME;
                Debug.Log("[PlayerTeleportStrategy] Camera lerp start (Transform): targetPitch=" + targetPitch + ", duration=" + duration);
                StartCameraPitchLerp(cameraTransform, null, targetPitch, duration);
            }
        }

        Debug.Log(
            "[PlayerTeleportStrategy] Teleport pre-velocity src=" + fromPortal.name +
            " dest=" + toPortal.name +
            " rbVel=" + rb.linearVelocity +
            " rbSpeed=" + rb.linearVelocity.magnitude +
            " oldVel=" + _oldLinearVelocity +
            " oldSpeed=" + _oldLinearVelocity.magnitude +
            " frame=" + Time.frameCount);

        Vector3 newVelocity = TransformDirectionAcrossPortals(
            fromPortal.transform,
            toPortal.transform,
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
            fromPortal.transform,
            toPortal.transform,
            _oldAngularVelocity);

        if (input != null)
        {
            if (IsFloorPortal(toPortal.transform))
            {
                input.SetPortalFallSpeedCap(targetSpeed);
            }
            else
            {
                input.ClearPortalFallSpeedCap();
            }
        }

        Debug.Log(
            "[PlayerTeleportStrategy] Portal exit src=" + fromPortal.name +
            " dest=" + toPortal.name +
            " entrySpeed=" + entrySpeed +
            " targetSpeed=" + targetSpeed +
            " exitVel=" + rb.linearVelocity +
            " exitSpeed=" + rb.linearVelocity.magnitude +
            " floor=" + IsFloorPortal(toPortal.transform) +
            " time=" + Time.time +
            " frame=" + Time.frameCount);

        // === VALVE-STYLE: Gestione oggetto tenuto in mano durante teleport del player ===
        if (input != null)
        {
            // Controlla se stiamo tenendo un oggetto
            GameObject heldObject = input.GetHeldObject();
            
            if (heldObject != null)
            {
                // Il player sta attraversando il portale con un oggetto in mano
                // Usa la logica Valve-style: toggle lo stato "opposite side"
                // toPortal = portale di USCITA del player
                input.OnPlayerTeleportedWithHeldObject(toPortal);
                Debug.Log("[PlayerTeleportStrategy] Player teleported while holding object");
            }
            
            // Cleanup del vecchio sistema BackPhantom (compatibilità)
            if (BackPhantom.HasHeldObject())
            {
                input.EndPortalHold();
                BackPhantom.ClearHeldObject();
            }
        }
    }

    private void UpdatePhantom(GameObject fromPortal, GameObject toPortal)
    {
        if (_phantom == null)
        {
            CreatePhantom(fromPortal, toPortal);
        }

        CalculatePhantomTransform(fromPortal, toPortal, _context.transform, out Vector3 targetPos, out Quaternion newRotation);

        _phantom.transform.SetPositionAndRotation(targetPos, newRotation);
        
        SyncPhantomAnimations();
    }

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

    private void CalculatePhantomTransform(GameObject fromPortal, GameObject toPortal, Transform original, out Vector3 position, out Quaternion rotation)
    {
        // Calculate position relative to source portal
        Vector3 localPos = fromPortal.transform.InverseTransformPoint(original.position);
        
        // Mirror X and Z for the destination
        Vector3 targetLocalPos = new Vector3(-localPos.x, localPos.y, -localPos.z);
        position = toPortal.transform.TransformPoint(targetLocalPos);

        // Calculate rotation
        Quaternion src = Quaternion.LookRotation(-fromPortal.transform.forward, fromPortal.transform.up);
        Quaternion dst = Quaternion.LookRotation(toPortal.transform.forward, toPortal.transform.up);
        Quaternion delta = dst * Quaternion.Inverse(src);
        
        rotation = delta * original.rotation;
    }

    private void CreatePhantom(GameObject fromPortal, GameObject toPortal)
    {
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

        // Strip components
        // We destroy all MonoBehaviours to stop logic.
        MonoBehaviour[] scripts = _phantom.GetComponentsInChildren<MonoBehaviour>();
        foreach (var script in scripts)
        {
            Object.Destroy(script);
        }

        // Destroy Physics
        Rigidbody[] rbs = _phantom.GetComponentsInChildren<Rigidbody>();
        foreach (var rb in rbs) Object.Destroy(rb);

        Collider[] cols = _phantom.GetComponentsInChildren<Collider>();
        foreach (var col in cols) Object.Destroy(col);

        CharacterController[] ccs = _phantom.GetComponentsInChildren<CharacterController>();
        foreach (var cc in ccs) Object.Destroy(cc);

        // Destroy Audio & Camera
        AudioListener[] als = _phantom.GetComponentsInChildren<AudioListener>();
        foreach (var al in als) Object.Destroy(al);
        
        AudioSource[] ass = _phantom.GetComponentsInChildren<AudioSource>();
        foreach (var audioSource in ass) Object.Destroy(audioSource);

        Camera[] cams = _phantom.GetComponentsInChildren<Camera>();
        foreach (var cam in cams) Object.Destroy(cam);
        
        // Keep Renderers and stack logic if needed, but for now we just keep the visual mesh.
    }

    private static Vector3 TransformDirectionAcrossPortals(Transform fromPortal, Transform toPortal, Vector3 direction)
    {
        Vector3 localDir = fromPortal.InverseTransformDirection(direction);
        localDir = new Vector3(-localDir.x, localDir.y, -localDir.z);
        return toPortal.TransformDirection(localDir);
    }

    private static bool IsFloorPortal(Transform portalTransform)
    {
        float upDot = Vector3.Dot(portalTransform.forward, Vector3.up);
        return Mathf.Abs(upDot) > FLOOR_PORTAL_DOT_THRESHOLD;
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

    private bool ShouldLerpToFloor(Transform srcPortal, Transform destPortal)
    {
        float dot = Vector3.Dot(destPortal.forward, Vector3.up);
        bool result = dot > FLOOR_PORTAL_DOT_THRESHOLD;
        Debug.Log("[PlayerTeleportStrategy] ShouldLerpToFloor: dot=" + dot + ", threshold=" + FLOOR_PORTAL_DOT_THRESHOLD + ", result=" + result);
        return result;
    }

    private void StartCameraPitchLerp(Transform cameraTransform, MouseLook cameraMouseLook, float targetPitch, float duration)
    {
        if (_cameraLerpRoutine != null)
        {
            _context.StopCoroutine(_cameraLerpRoutine);
            _cameraLerpRoutine = null;
        }

        float startPitch = NormalizeAngle(cameraTransform.localEulerAngles.x);
        Debug.Log("[PlayerTeleportStrategy] Camera lerp setup: startPitch=" + startPitch + ", targetPitch=" + targetPitch + ", duration=" + duration);

        _cameraLerpRoutine = _context.StartCoroutine(LerpCameraPitch(cameraTransform, cameraMouseLook, targetPitch, duration));
    }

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
        Debug.Log("[PlayerTeleportStrategy] Camera lerp complete: targetPitch=" + targetPitch + ", duration=" + duration);
        _cameraLerpRoutine = null;
    }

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
    private static float NormalizeAngle(float angle)
    {
        return Mathf.DeltaAngle(0f, angle);
    }

    private void SetLayerRecursively(GameObject obj, int newLayer)
    {
        obj.layer = newLayer;
        foreach (Transform child in obj.transform)
        {
            SetLayerRecursively(child.gameObject, newLayer);
        }
    }

}

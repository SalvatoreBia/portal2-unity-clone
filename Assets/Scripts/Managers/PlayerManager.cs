using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class PlayerManager : MonoBehaviour, IGameManager
{

    private const float JUMP_ANIMATION_PULSE_DURATION = 0.1f;
    private const float FALLING_RAYCAST_DISTANCE = 2.0f;
    private const float MOVEMENT_DEADZONE = 0.01f;
    private const float WALK_FORWARD_DOT_TOLERANCE = -0.01f;

    [SerializeField] private GameObject _player;

    private FPSInput fpsInput;
    private PortalGunSway portalGunSway;
    private MouseLook[] mouseLooks;
    private PlayerSoundCommunicator soundCommunicator;

    public PlayerSoundCommunicator SoundCommunicator => soundCommunicator;

    public ManagerStatus status { get; private set; }

    public void Startup()
    {
        status = ManagerStatus.Started;

        if (_player == null) _player = GameObject.FindWithTag("Player");
        if (_player != null)
        {
            fpsInput = _player.GetComponent<FPSInput>();
            portalGunSway = _player.GetComponentInChildren<PortalGunSway>();
            mouseLooks = _player.GetComponentsInChildren<MouseLook>(true);
            soundCommunicator = _player.GetComponent<PlayerSoundCommunicator>();

            if (portalGunSway != null)
            {
                // 1 = Active, 0 = Inactive
                bool effectsActive = PlayerPrefs.GetInt("WeaponEffects", 1) == 1;
                portalGunSway.enableSway = effectsActive;
                portalGunSway.enableBobbing = effectsActive;
                portalGunSway.enableRecoil = effectsActive;
            }
        }
    }

    public GameObject GetPlayer()
    {
        if (_player != null)
        {
            return _player;
        }
        else
        {
            _player = GameObject.FindWithTag("Player");
            if (_player == null)
            {
                Debug.LogError("Player not found!");
            }
            return _player;
        }
    }

    public void SetHoldingObject(bool isHolding)
    {
        // Se stiamo tenendo un oggetto, l'arma va abbassata (Hold = false)
        // Se NON stiamo tenendo nulla, l'arma va alzata (Hold = true)
        if (portalGunSway != null)
        {
            portalGunSway.Hold(!isHolding);
        }
    }

    public bool IsHoldingObject()
    {
        return fpsInput != null && fpsInput.GetHeldObject() != null;
    }

    private float _jumpAnimTimer;
    private bool _wasJumping;

    void Update()
    {
        if (fpsInput != null)
        {
            // Detect Rising Edge of Jump (False -> True)
            bool isJumping = fpsInput.IsJumping;
            if (isJumping && !_wasJumping)
            {
                // Start pulse
                _jumpAnimTimer = JUMP_ANIMATION_PULSE_DURATION;
            }
            _wasJumping = isJumping;
        }

        // Countdown led by time
        if (_jumpAnimTimer > 0)
        {
            _jumpAnimTimer -= Time.deltaTime;
        }
    }

    public float AnimationSpeed
    {
        get
        {
            if (fpsInput == null) return 0f;
            // Use rigidbody velocity directly for horizontal speed
            Vector3 vel = fpsInput.GetComponent<Rigidbody>().linearVelocity;
            return new Vector3(vel.x, 0, vel.z).magnitude;
        }
    }

    public bool AnimationIsJumping => _jumpAnimTimer > 0;

    // "Falling" per l'animator: true se sotto i piedi c'è aria per 2 metri
    public bool AnimationIsFalling
    {
        get
        {
            if (_player == null) return false;
            // Raycast verso il basso
            // Se NON colpiamo nulla, siamo in "falling" (aria sotto)
            return !Physics.Raycast(_player.transform.position, Vector3.down, FALLING_RAYCAST_DISTANCE);
        }
    }

    // "WalkForward": true se ci muoviamo nei 180 gradi frontali
    public bool AnimationWalkForward
    {
        get
        {
            if (fpsInput == null || _player == null) return false;

            Vector3 vel = fpsInput.GetComponent<Rigidbody>().linearVelocity;
            Vector3 horizontalVel = new Vector3(vel.x, 0, vel.z);

            // Se siamo fermi, non stiamo camminando "avanti"
            if (horizontalVel.sqrMagnitude < MOVEMENT_DEADZONE) return false;

            // Dot product tra direzione movimento e forward del player
            // Dot > 0 significa che l'angolo è < 90 gradi (quindi nei 180 frontali)
            // Aggiungiamo una piccola tolleranza (-0.1f) se necessario, o usiamo 0 puro.
            // Richiesta: "nei 180 gradi davanti a lui" -> Dot >= 0
            float dot = Vector3.Dot(horizontalVel.normalized, _player.transform.forward);
            return dot >= WALK_FORWARD_DOT_TOLERANCE;
        }
    }

    public void Kill()
    {
        if (Managers.GameMenu != null)
        {
            Managers.GameMenu.ShowGameOver();
        }
    }

    public void SetMouseSensitivity(float value)
    {
        PlayerPrefs.SetFloat("MouseSensitivity", value);
        PlayerPrefs.Save();

        if (mouseLooks != null)
        {
            foreach (var ml in mouseLooks)
            {
                ml.UpdateSensitivity(value);
            }
        }
    }

    public void SetWeaponEffects(bool value)
    {
        PlayerPrefs.SetInt("WeaponEffects", value ? 1 : 0);
        PlayerPrefs.Save();

        if (portalGunSway != null)
        {
            portalGunSway.enableSway = value;
            portalGunSway.enableBobbing = value;
            portalGunSway.enableRecoil = value;
        }
    }
}
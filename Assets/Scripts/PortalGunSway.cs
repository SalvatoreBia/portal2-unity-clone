using UnityEngine;

public class PortalGunSway : MonoBehaviour
{
    private const float HORIZONTAL_SPEED_THRESHOLD = 0.1f;
    private const float BOB_SPEED_MULTIPLIER = 0.5f;
    private const float BOB_LERP_SPEED = 10f;
    private const float IDLE_LERP_SPEED = 5f;
    private const float LANDING_VELOCITY_THRESHOLD = -3.0f;
    private const float LANDING_STOP_THRESHOLD = -0.1f;

    [Header("Riferimenti")]
    [SerializeField] private Rigidbody playerRigidbody;

    [Header("Impostazioni Generali")]
    public bool enableSway = true;
    public bool enableBobbing = true;

    [Header("Sway Fisico (Rotazione)")]
    public float swayIntensity = 1.5f;
    public float smoothRot = 8f;

    [Header("Bobbing Fisico (Movimento)")]
    public float walkBobSpeed = 2f;
    public float walkBobAmount = 0.05f;
    
    [Header("Impatto Atterraggio")]
    public float landImpactIntensity = 0.1f;
    public float landSmooth = 5f;

    [Header("Rinculo (Shot)")]
    public bool enableRecoil = true;
    public float recoilRotAmount = 3f; // Rotazione verso l'alto
    public float recoilPosAmount = 0.05f; // Movimento all'indietro
    public float recoilSpeed = 10f; // Velocità di ritorno

    private Vector3 _initialPos;
    private Quaternion _initialRot;
    private float _bobTimer;
    private float _lastVerticalVelocity;
    private float _impactOffset;

    private float _currentRecoilRotX;
    private float _currentRecoilZ;

    void Start()
    {
        _initialPos = transform.localPosition;
        _initialRot = transform.localRotation;

        if (playerRigidbody == null)
            Debug.LogWarning("Player Rigidbody non assegnato a PortalGunSway!");
    }

    void Update()
    {
        if (playerRigidbody == null) return;

        HandleRecoilRecovery();
        HandleSway();
        HandlePhysicalBob();
        HandleLandingImpact();
    }

    private void HandleSway()
    {
        // Sway basato sull'input del mouse per simulare il peso dell'arma
        float mouseX = enableSway ? Input.GetAxis("Mouse X") * swayIntensity : 0f;
        float mouseY = enableSway ? Input.GetAxis("Mouse Y") * swayIntensity : 0f;

        Quaternion targetRotX = Quaternion.AngleAxis(-mouseY + _currentRecoilRotX, Vector3.right);
        Quaternion targetRotY = Quaternion.AngleAxis(mouseX, Vector3.up);
        Quaternion targetRotation = _initialRot * targetRotX * targetRotY;

        transform.localRotation = Quaternion.Slerp(transform.localRotation, targetRotation, Time.deltaTime * smoothRot);
    }

    private void HandlePhysicalBob()
    {
        // Aggiorniamo il fattore di hold frame per frame
        HandleHoldAnimation();

        // Usiamo la velocità reale del Rigidbody per il movimento del passo
        Vector3 vel = playerRigidbody.linearVelocity; // Unity 2023+. Per versioni vecchie usa .velocity
        float horizontalSpeed = new Vector2(vel.x, vel.z).magnitude;

        Vector3 finalOffset = Vector3.Lerp(holsteredOffset, Vector3.zero, _holdFactor);

        if (enableBobbing && horizontalSpeed > HORIZONTAL_SPEED_THRESHOLD)
        {
            // Il ritmo dell'oscillazione dipende da quanto corre il player
            _bobTimer += Time.deltaTime * (horizontalSpeed * walkBobSpeed * BOB_SPEED_MULTIPLIER);
            
            float offsetX = Mathf.Cos(_bobTimer) * walkBobAmount;
            float offsetY = Mathf.Sin(_bobTimer * 2f) * walkBobAmount; // Movimento a "8"

            Vector3 targetPos = _initialPos + finalOffset + new Vector3(offsetX, offsetY + _impactOffset, _currentRecoilZ);
            
            // Quando l'arma è abbassa (holstered), riduciamo bobbing e sway per pulizia visiva?
            // Per ora lasciamo il bobbing attivo anche se bassa, ma interpoliamo la pos base.
            
            transform.localPosition = Vector3.Lerp(transform.localPosition, targetPos, Time.deltaTime * BOB_LERP_SPEED);
        }
        else
        {
            _bobTimer = 0;
            // Ritorno fluido alla posizione di riposo mantenendo l'eventuale offset di atterraggio
            Vector3 targetPos = _initialPos + finalOffset + new Vector3(0, _impactOffset, _currentRecoilZ);
            transform.localPosition = Vector3.Lerp(transform.localPosition, targetPos, Time.deltaTime * IDLE_LERP_SPEED);
        }
    }

    private void HandleLandingImpact()
    {
        float currentVerticalVel = playerRigidbody.linearVelocity.y;

        // Rileva l'impatto: se cadeva velocemente e ora si è fermato
        if (enableBobbing && _lastVerticalVelocity < LANDING_VELOCITY_THRESHOLD && currentVerticalVel >= LANDING_STOP_THRESHOLD)
        {
            _impactOffset = -landImpactIntensity;
        }

        // Ritorno graduale alla posizione verticale iniziale
        _impactOffset = Mathf.Lerp(_impactOffset, 0, Time.deltaTime * landSmooth);
        _lastVerticalVelocity = currentVerticalVel;
    }

    private void HandleRecoilRecovery()
    {
        _currentRecoilRotX = Mathf.Lerp(_currentRecoilRotX, 0, Time.deltaTime * recoilSpeed);
        _currentRecoilZ = Mathf.Lerp(_currentRecoilZ, 0, Time.deltaTime * recoilSpeed);
    }

    // ================== HOLD ANIMATION ==================
    [Header("Hold Animation (Imbracciare)")]
    public Vector3 holsteredOffset = new Vector3(0, -0.5f, 0); // Posizione arma abbassata
    public float holdSmooth = 5f;
    
    private float _holdFactor = 1.0f; // 1 = Imbracciata, 0 = Holstered
    private bool _isHoldingGun = true;

    public void Hold(bool hold)
    {
        _isHoldingGun = hold;
    }

    private void HandleHoldAnimation()
    {
        float target = _isHoldingGun ? 1.0f : 0.0f;
        _holdFactor = Mathf.Lerp(_holdFactor, target, Time.deltaTime * holdSmooth);
    }
    // ====================================================

    public void Shot()
    {
        if (!enableRecoil) return;

        // Rinculo impulsivo
        _currentRecoilRotX -= recoilRotAmount;
        _currentRecoilZ -= recoilPosAmount;
    }
}
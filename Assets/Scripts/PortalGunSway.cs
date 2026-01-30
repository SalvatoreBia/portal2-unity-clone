using UnityEngine;

public class PortalGunSway : MonoBehaviour
{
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

    private Vector3 _initialPos;
    private Quaternion _initialRot;
    private float _bobTimer;
    private float _lastVerticalVelocity;
    private float _impactOffset;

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

        HandleSway();
        HandlePhysicalBob();
        HandleLandingImpact();
    }

    private void HandleSway()
    {
        // Sway basato sull'input del mouse per simulare il peso dell'arma
        float mouseX = enableSway ? Input.GetAxis("Mouse X") * swayIntensity : 0f;
        float mouseY = enableSway ? Input.GetAxis("Mouse Y") * swayIntensity : 0f;

        Quaternion targetRotX = Quaternion.AngleAxis(-mouseY, Vector3.right);
        Quaternion targetRotY = Quaternion.AngleAxis(mouseX, Vector3.up);
        Quaternion targetRotation = _initialRot * targetRotX * targetRotY;

        transform.localRotation = Quaternion.Slerp(transform.localRotation, targetRotation, Time.deltaTime * smoothRot);
    }

    private void HandlePhysicalBob()
    {
        // Usiamo la velocità reale del Rigidbody per il movimento del passo
        Vector3 vel = playerRigidbody.linearVelocity; // Unity 2023+. Per versioni vecchie usa .velocity
        float horizontalSpeed = new Vector2(vel.x, vel.z).magnitude;

        if (enableBobbing && horizontalSpeed > 0.1f)
        {
            // Il ritmo dell'oscillazione dipende da quanto corre il player
            _bobTimer += Time.deltaTime * (horizontalSpeed * walkBobSpeed * 0.5f);
            
            float offsetX = Mathf.Cos(_bobTimer) * walkBobAmount;
            float offsetY = Mathf.Sin(_bobTimer * 2f) * walkBobAmount; // Movimento a "8"

            Vector3 targetPos = _initialPos + new Vector3(offsetX, offsetY + _impactOffset, 0);
            transform.localPosition = Vector3.Lerp(transform.localPosition, targetPos, Time.deltaTime * 10f);
        }
        else
        {
            _bobTimer = 0;
            // Ritorno fluido alla posizione di riposo mantenendo l'eventuale offset di atterraggio
            Vector3 targetPos = _initialPos + new Vector3(0, _impactOffset, 0);
            transform.localPosition = Vector3.Lerp(transform.localPosition, targetPos, Time.deltaTime * 5f);
        }
    }

    private void HandleLandingImpact()
    {
        float currentVerticalVel = playerRigidbody.linearVelocity.y;

        // Rileva l'impatto: se cadeva velocemente e ora si è fermato
        if (_lastVerticalVelocity < -3.0f && currentVerticalVel >= -0.1f)
        {
            _impactOffset = -landImpactIntensity;
        }

        // Ritorno graduale alla posizione verticale iniziale
        _impactOffset = Mathf.Lerp(_impactOffset, 0, Time.deltaTime * landSmooth);
        _lastVerticalVelocity = currentVerticalVel;
    }
}
using UnityEngine;
using System.Collections;

[RequireComponent(typeof(Animator))]
[RequireComponent(typeof(SoundSource))]
public class FaithPlate : MonoBehaviour
{
    [Header("Configuration")]
    [SerializeField] private Collider triggerCollider;
    
    [Header("Launch Settings")]
    public float verticalForce = 15f;
    public float forwardForce = 20f;

    private Animator _animator;
    private SoundSource _soundSource;
    private bool _isCoolingDown = false;

    private void Awake()
    {
        _animator = GetComponent<Animator>();
        _soundSource = GetComponent<SoundSource>();

        // Setup trigger relay if collider is on a different object
        if (triggerCollider != null && triggerCollider.gameObject != this.gameObject)
        {
            FaithPlateTrigger trigger = triggerCollider.gameObject.GetComponent<FaithPlateTrigger>();
            if (trigger == null)
            {
                trigger = triggerCollider.gameObject.AddComponent<FaithPlateTrigger>();
            }
            trigger.Initialize(this);
        }
    }

    // Called by the relay or directly if on the same object
    public void OnTriggerEnter(Collider other)
    {
        if (_isCoolingDown) return;

        if (other.CompareTag("Player"))
        {
            LaunchPlayer(other);
        }
        else 
        {
            LaunchObject(other);
        }
    }

    private void LaunchPlayer(Collider player)
    {
        Rigidbody rb = player.GetComponent<Rigidbody>();
        if (rb == null) return;

        FPSInput fpsInput = player.GetComponent<FPSInput>();
       
        StartCoroutine(CooldownRoutine());

        if (fpsInput != null)
        {
            fpsInput.SetLaunchedByFaithPlate(true);
        }

        PerformLaunch(rb, player.transform);
    }

    private void LaunchObject(Collider obj)
    {
        Rigidbody rb = obj.GetComponent<Rigidbody>();
        if (rb == null) return;

        StartCoroutine(CooldownRoutine());
        PerformLaunch(rb, obj.transform);
    }

    private void PerformLaunch(Rigidbody rb, Transform objTransform)
    {
        // 1. Calcola direzione (Up + Forward del Faith Plate in world space)
        Vector3 launchForce = (transform.up * verticalForce) + (transform.forward * forwardForce);

        // 2. Azzera velocità
        rb.linearVelocity = Vector3.zero;

        // 3. Stacca da terra se è il player (o oggetto) per evitare attrito immediato
        objTransform.position += Vector3.up * 0.3f;

        // 4. Applica forza
        rb.AddForce(launchForce, ForceMode.VelocityChange);

        // 5. Animazione
        if (_animator != null)
        {
            _animator.SetBool("launch", true);
        }

        // 6. Sound
        if (_soundSource != null)
        {
            _soundSource.PlayOneShot();
        }
    }

    private void LateUpdate()
    {
        if (_animator != null)
        {
            _animator.SetBool("launch", false);
        }
    }

    private IEnumerator CooldownRoutine()
    {
        _isCoolingDown = true;
        yield return new WaitForSeconds(0.5f);
        _isCoolingDown = false;
    }
}

// Relay component to handle child triggers
public class FaithPlateTrigger : MonoBehaviour
{
    private FaithPlate _parentPlate;

    public void Initialize(FaithPlate plate)
    {
        _parentPlate = plate;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (_parentPlate != null)
        {
            _parentPlate.OnTriggerEnter(other);
        }
    }
}

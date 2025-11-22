using UnityEngine;

[RequireComponent(typeof(Collider))]
[RequireComponent(typeof(Renderer))]
public class EmancipationGrill : MonoBehaviour
{
    [Header("Impostazioni Iniziali")]
    [SerializeField] private bool enabledAtStart = true;

    private Renderer _renderer;
    private Collider _collider;

    void Awake()
    {
        _renderer = GetComponent<Renderer>();
        _collider = GetComponent<Collider>();
    }

    void Start()
    {
        // Imposta lo stato iniziale
        if (enabledAtStart) Enable();
        else Disable();
    }

    void OnTriggerEnter(Collider other)
    {
        // Se la griglia è spenta, non fare nulla (anche se il trigger scattasse per errore)
        if (!_collider.enabled) return;

        // Caso 1: È il Player?
        if (other.CompareTag("Player"))
        {
            // Cerca lo script PortalShooting sul player o sui suoi figli (es. Camera)
            PortalShooting ps = other.GetComponentInChildren<PortalShooting>();
            
            if (ps != null)
            {
                ps.DestroyPortals();
            }
        }
        // Caso 2: È qualcos'altro (es. un cubo)?
        else
        {
            // Vaporizza l'oggetto (puoi aggiungere un effetto particellare qui prima del Destroy)
            Destroy(other.gameObject);
        }
    }

    // Questi metodi sono pubblici per essere chiamati dagli UnityEvents del PressureButton
    public void Enable()
    {
        _renderer.enabled = true;
        _collider.enabled = true; // Riattiva il muro/trigger
    }

    public void Disable()
    {
        _renderer.enabled = false;
        _collider.enabled = false; // Disattiva il muro/trigger così ci passi attraverso
    }
}
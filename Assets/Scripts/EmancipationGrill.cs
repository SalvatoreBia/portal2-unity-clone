using UnityEngine;

[RequireComponent(typeof(Collider))]
[RequireComponent(typeof(Renderer))]
public class EmancipationGrill : MonoBehaviour
{
    [Header("Impostazioni Iniziali")]
    [SerializeField] private bool enabledAtStart = true;

    void Start()
    {
        // Imposta lo stato iniziale
        if (enabledAtStart) Enable();
        else Disable();
    }

    void OnTriggerEnter(Collider other)
    {
        // Fix Problema 1: Controllo più robusto per il Player
        // Se l'oggetto ha il tag Player OPPURE ha lo script PortalShooting (o CharacterController), è il player.
        bool isPlayer = other.CompareTag("Player") 
                        || other.GetComponentInChildren<PortalShooting>() != null
                        || other.GetComponent<CharacterController>() != null;

        if (isPlayer)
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
        // Fix Problema 2: Abilita TUTTI i renderer e collider (inclusi figli) per evitare blocchi invisibili
        foreach(var r in GetComponentsInChildren<Renderer>()) r.enabled = true;
        foreach(var c in GetComponentsInChildren<Collider>()) c.enabled = true;
    }

    public void Disable()
    {
        // Fix Problema 2: Disabilita TUTTI i renderer e collider (inclusi figli)
        foreach(var r in GetComponentsInChildren<Renderer>()) r.enabled = false;
        foreach(var c in GetComponentsInChildren<Collider>()) c.enabled = false;
    }
}
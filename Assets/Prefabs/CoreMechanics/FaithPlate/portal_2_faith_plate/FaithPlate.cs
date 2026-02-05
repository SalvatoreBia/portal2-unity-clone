using UnityEngine;
using System.Collections; // Serve per il Cooldown

public class FaithPlate : MonoBehaviour
{
    [Header("Regola la Spinta")]
    public float forzaVersoAlto = 15f; // Valori più bassi perché usiamo VelocityChange
    public float forzaInAvanti = 30f;  // Valori più bassi perché usiamo VelocityChange

    [Header("Nome Animazione")]
    public string nomeAnimazione = "Launch"; 

    private Animator _anim;
    private bool _isCoolingDown = false; // Evita doppi lanci

    private void Start()
    {
        _anim = GetComponent<Animator>();
    }

    private void OnTriggerEnter(Collider other)
    {
        // Se siamo in cooldown, ignora tutto
        if (_isCoolingDown) return;

        if (other.CompareTag("Player"))
        {
            Rigidbody rb = other.GetComponent<Rigidbody>();

            if (rb != null)
            {
                // 1. Attiva il Cooldown (aspetta 0.5 secondi prima di poter rilanciare)
                StartCoroutine(CooldownRoutine());

                // 2. Calcola direzione
                Vector3 spintaFinale = (transform.up * forzaVersoAlto) + (transform.forward * forzaInAvanti);

                // 3. IL TRUCCO: Azzera velocità E stacca il player da terra
                rb.linearVelocity = Vector3.zero; 
                
                // Spostiamo il player 10cm in su per evitare l'attrito del pavimento
                other.transform.position += Vector3.up * 0.1f;

                // 4. Applica forza ignorando la massa (più consistente)
                rb.AddForce(spintaFinale, ForceMode.VelocityChange);

                // 5. Animazione
                if (_anim != null)
                {
                    _anim.Play(nomeAnimazione);
                }
            }
        }
    }

    // Timer di sicurezza
    IEnumerator CooldownRoutine()
    {
        _isCoolingDown = true;
        yield return new WaitForSeconds(0.5f); // Aspetta mezzo secondo
        _isCoolingDown = false;
    }
}
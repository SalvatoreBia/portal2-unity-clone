using UnityEngine;
using System.Collections; // Serve per il Cooldown

public class FaithPlate : MonoBehaviour
{
    [Header("Regola la Spinta")]
    public float forzaVersoAlto = 15f; // Valori più bassi perché usiamo VelocityChange
    public float forzaInAvanti = 20f;  // Valori più bassi perché usiamo VelocityChange

    [Header("Nome Animazione")]
    public string nomeAnimazione = "Launch"; 

    private Animator _anim;
    private bool _isCoolingDown = false; // Evita doppi lanci

    private void Start()
    {
        _anim = GetComponentInChildren<Animator>(); 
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

                // 2. Blocca l'input WASD del player finché non atterra o tocca un muro
                FPSInput fpsInput = other.GetComponent<FPSInput>();
                if (fpsInput != null)
                {
                    fpsInput.SetLaunchedByFaithPlate(true);
                }

                // 3. Calcola direzione
                forzaInAvanti = -forzaInAvanti; // Inverte la direzione per coerenza con il modello
                Vector3 spintaFinale = (transform.up * forzaVersoAlto) + (transform.forward * forzaInAvanti);

                // 4. IL TRUCCO: Azzera velocità E stacca il player da terra
                rb.linearVelocity = Vector3.zero; 
                
                // Spostiamo il player 10cm in su per evitare l'attrito del pavimento
                other.transform.position += Vector3.up * 0.1f;

                // 5. Applica forza ignorando la massa (più consistente)
                rb.AddForce(spintaFinale, ForceMode.VelocityChange);

                // 6. Animazione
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
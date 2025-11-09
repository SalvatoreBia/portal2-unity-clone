using System.Collections.Generic;
using System.Linq;
using UnityEngine;

[DisallowMultipleComponent]
public class PressureButton : MonoBehaviour
{
    [Header("Impostazioni")]
    [SerializeField] private string animatorBool = "pressed"; // nome del parametro bool nell'Animator
    [SerializeField] private float massThreshold = 10f;       // massa per premere
    [SerializeField] private float releaseDelta = 1f;         // isteresi: rilascia a (soglia - delta)

    private Transform pressurePlate;
    private Collider plateTrigger;
    private Animator animator;

    // Per evitare doppi conteggi con più colliders dello stesso Rigidbody
    private class Entry { public int count; public float mass; }
    private readonly Dictionary<Rigidbody, Entry> active = new();

    private float totalMass = 0f;
    private bool isPressed = false;

    private void Awake()
    {
        // 1) Animator sul root (PressButton)
        animator = GetComponent<Animator>();
        if (!animator)
        {
            Debug.LogError("[PressureButton] Nessun Animator trovato su PressButton.");
            enabled = false; return;
        }

        // 2) Trova PressurePlate per nome
        pressurePlate = transform.Find("PressurePlate");
        if (!pressurePlate)
        {
            pressurePlate = GetComponentsInChildren<Transform>(true)
                            .FirstOrDefault(t => t.name == "PressurePlate");
        }
        if (!pressurePlate)
        {
            Debug.LogError("[PressureButton] 'PressurePlate' non trovata.");
            enabled = false; return;
        }

        // 3) Trigger sullo stesso GO della PressurePlate (sopra)
        plateTrigger = pressurePlate.GetComponents<Collider>()
                        .FirstOrDefault(c => c.enabled && c.isTrigger);
        if (!plateTrigger)
        {
            Debug.LogError("[PressureButton] Nessun collider trigger trovato su PressurePlate.");
            enabled = false; return;
        }
        plateTrigger.isTrigger = true;

        // 4) Assicura un Rigidbody kinematic sul root (opzionale ma utile per compound)
        var rb = GetComponent<Rigidbody>();
        if (!rb) rb = gameObject.AddComponent<Rigidbody>();
        rb.isKinematic = true; rb.useGravity = false;

        // 5) Attacca un relay sul trigger per ricevere OnTriggerEnter/Exit lì
        var relay = plateTrigger.gameObject.AddComponent<TriggerRelay>();
        relay.Init(this);
    }

    private void SetAnimator(bool pressed)
    {
        if (isPressed == pressed) return;
        isPressed = pressed;
        animator.SetBool(animatorBool, isPressed);
        // Debug opzionale:
        // Debug.Log(isPressed ? "[PressureButton] Premuto" : "[PressureButton] Rilasciato");
    }

    private void UpdatePressedState()
    {
        // Premi a soglia, rilascia sotto soglia - releaseDelta
        if (!isPressed && totalMass >= massThreshold) SetAnimator(true);
        else if (isPressed && totalMass <= Mathf.Max(0f, massThreshold - releaseDelta)) SetAnimator(false);
    }

    // Chiamate dal relay del trigger
    internal void OnRBEnter(Rigidbody rb)
    {
        if (!rb) return;
        if (!active.TryGetValue(rb, out var e))
        {
            e = new Entry { count = 0, mass = rb.mass };
            active.Add(rb, e);
            totalMass += e.mass; // primo ingresso di questo RB
        }
        e.count++;
        UpdatePressedState();
    }

    internal void OnRBExit(Rigidbody rb)
    {
        if (!rb) return;
        if (active.TryGetValue(rb, out var e))
        {
            e.count--;
            if (e.count <= 0)
            {
                totalMass -= e.mass;
                active.Remove(rb);
            }
            UpdatePressedState();
        }
    }

    // --- helper annidato che inoltra gli eventi del trigger ---
    private class TriggerRelay : MonoBehaviour
    {
        private PressureButton owner;

        public void Init(PressureButton o)
        {
            owner = o;
            var col = GetComponent<Collider>();
            if (col) col.isTrigger = true;
        }

        private void OnTriggerEnter(Collider other)
        {
            // Conta solo cose con Rigidbody (player/oggetti appoggiati)
            var rb = other.attachedRigidbody;
            if (rb != null) owner.OnRBEnter(rb);
        }

        private void OnTriggerExit(Collider other)
        {
            var rb = other.attachedRigidbody;
            if (rb != null) owner.OnRBExit(rb);
        }
    }
}

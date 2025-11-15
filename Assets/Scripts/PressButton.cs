using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Events;

[DisallowMultipleComponent]
public class PressureButton : MonoBehaviour
{
    [Header("Impostazioni")]
    [SerializeField] private string animatorBool = "pressed"; // nome del parametro bool nell'Animator
    [SerializeField] private Collider plateTrigger;
    
    public UnityEvent OnActivatedEvent;
    private Animator animator;

    // Tenere traccia degli oggetti (GameObject) che attivano la piastra
    private readonly HashSet<GameObject> activeObjects = new HashSet<GameObject>();
    private bool isPressed = false;

    private void Awake()
    {
        animator = GetComponent<Animator>();
        if (!animator)
        {
            Debug.LogError("[PressureButton] Nessun Animator trovato su PressButton.");
            enabled = false; return;
        }

        var relay = plateTrigger.gameObject.AddComponent<TriggerRelay>();
        relay.Init(this);
    }

    private void SetAnimator(bool pressed)
    {
        if (isPressed == pressed) return;
        isPressed = pressed;
        animator.SetBool(animatorBool, isPressed);
    }

    private void UpdatePressedState()
    {
        // Attiva se c'è almeno un oggetto valido sopra la piastra
        SetAnimator(activeObjects.Count > 0);
    }

    // Chiamate dal relay del trigger: riceviamo il Collider e decidiamo se l'oggetto
    // è un attivatore controllando la presenza del component con nome "ActivatePress".
    internal void OnColliderEnter(Collider other)
    {
        if (other == null) return;
        // preferiamo associare l'attivatore al GameObject del Rigidbody se presente,
        // altrimenti al GameObject del collider stesso
        var go = other.attachedRigidbody != null ? other.attachedRigidbody.gameObject : other.gameObject;
        if (go == null) return;

        // Uso GetComponent(string) per evitare di dover conoscere il tipo a compile-time.
        var hasActivate = go.GetComponent("ActivatePress") != null;
        Debug.Log($"[PressureButton] OnColliderEnter: {go.name} has ActivatePress={hasActivate}");
        if (hasActivate)
        {
            if (activeObjects.Add(go)) // aggiunge solo se non presente
            {
                OnActivatedEvent.Invoke();
                Debug.Log($"[PressureButton] Activated by {go.name} (active count: {activeObjects.Count})");
                UpdatePressedState();
            }
        }
    }

    internal void OnColliderExit(Collider other)
    {
        if (other == null) return;
        var go = other.attachedRigidbody != null ? other.attachedRigidbody.gameObject : other.gameObject;
        if (go == null) return;

        var removed = activeObjects.Remove(go);
        Debug.Log($"[PressureButton] OnColliderExit: {go.name} removed={removed} (active count: {activeObjects.Count})");
        if (removed)
            UpdatePressedState();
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
            // Inoltra il collider al proprietario; sarà lui a decidere se attivare
            owner.OnColliderEnter(other);
        }

        private void OnTriggerExit(Collider other)
        {
            owner.OnColliderExit(other);
        }
    }
}

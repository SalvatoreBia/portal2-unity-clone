using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events; // NUOVO: Necessario per gli eventi

[DisallowMultipleComponent]
public class PressureButton : MonoBehaviour
{
    [Header("Impostazioni")]
    [SerializeField] private string animatorBool = "pressed";
    [SerializeField] private Collider plateTrigger;
    
    [Header("Eventi")] // NUOVO
    public UnityEvent OnPressed;  // NUOVO: Evento quando si attiva
    public UnityEvent OnReleased; // NUOVO: Evento quando si disattiva

    private Animator animator;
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

    private void SetPressedState(bool pressed)
    {
        if (isPressed == pressed) return; // Se lo stato non cambia, non fare nulla

        isPressed = pressed;
        animator.SetBool(animatorBool, isPressed);

        // NUOVO: Invoca gli eventi
        if (isPressed)
        {
            Debug.Log("[PressureButton] Evento OnPressed invocato");
            OnPressed?.Invoke();
        }
        else
        {
            Debug.Log("[PressureButton] Evento OnReleased invocato");
            OnReleased?.Invoke();
        }
    }

    private void UpdatePressedState()
    {
        SetPressedState(activeObjects.Count > 0);
    }

    internal void OnColliderEnter(Collider other)
    {
        if (other == null) return;
        var go = other.attachedRigidbody != null ? other.attachedRigidbody.gameObject : other.gameObject;
        if (go == null) return;

        // Cerca il componente per nome, come nel tuo script originale
        var hasActivate = go.GetComponent("ActivatePress") != null;
        
        if (hasActivate)
        {
            if (activeObjects.Add(go))
            {
                UpdatePressedState();
            }
        }
    }

    internal void OnColliderExit(Collider other)
    {
        if (other == null) return;
        var go = other.attachedRigidbody != null ? other.attachedRigidbody.gameObject : other.gameObject;
        if (go == null) return;

        if (activeObjects.Remove(go))
        {
            UpdatePressedState();
        }
    }

    private class TriggerRelay : MonoBehaviour
    {
        private PressureButton owner;

        public void Init(PressureButton o)
        {
            owner = o;
            var col = GetComponent<Collider>();
            if (col) col.isTrigger = true;
        }

        private void OnTriggerEnter(Collider other) => owner.OnColliderEnter(other);
        private void OnTriggerExit(Collider other) => owner.OnColliderExit(other);
    }
}
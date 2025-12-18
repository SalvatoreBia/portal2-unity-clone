using UnityEngine;
using UnityEngine.Events; // NUOVO: Necessario per gli eventi

[RequireComponent(typeof(Animator))]
public class PedestalButton : MonoBehaviour
{
    private Animator anim;
    private bool isHeld;

    [Header("Eventi")] // NUOVO
    public UnityEvent OnPressed;  // NUOVO: Evento quando si attiva
    public UnityEvent OnReleased; // NUOVO: Evento quando si disattiva


    void Awake()
    {
        anim = GetComponent<Animator>();
    }

    public void Press()
    {
        if (isHeld) return;
        isHeld = true;
        anim.SetBool("held", true);
        Debug.Log("[PressureButton] Evento OnPressed invocato");
        OnPressed?.Invoke();
    }

    public void StopPress()
    {
        if (!isHeld) return;
        isHeld = false;
        anim.SetBool("held", false);
        Debug.Log("[PressureButton] Evento OnReleased invocato");
        OnReleased?.Invoke();
    }
}

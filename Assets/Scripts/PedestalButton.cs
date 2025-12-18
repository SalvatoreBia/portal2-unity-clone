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

    [Header("Settings")]
    [SerializeField] private float minPressDuration = 2.0f;
    private float lastPressTime = -10f;

    void Awake()
    {
        anim = GetComponent<Animator>();
    }

    public void Press()
    {
        if (isHeld) return;
        
        // Se stavo aspettando di rilasciarlo ma lo ripremo, annullo il rilascio
        CancelInvoke(nameof(Release));
        
        isHeld = true;
        lastPressTime = Time.time;
        anim.SetBool("held", true);
        Debug.Log("[PedestalButton] Evento OnPressed invocato");
        OnPressed?.Invoke();
    }

    public void StopPress()
    {
        if (!isHeld) return;

        float timeSincePress = Time.time - lastPressTime;
        if (timeSincePress >= minPressDuration)
        {
            Release();
        }
        else
        {
            Invoke(nameof(Release), minPressDuration - timeSincePress);
        }
    }

    private void Release()
    {
        if (!isHeld) return; 

        isHeld = false;
        anim.SetBool("held", false);
        Debug.Log("[PedestalButton] Evento OnReleased invocato");
        OnReleased?.Invoke();
    }
}

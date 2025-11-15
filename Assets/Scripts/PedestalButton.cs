using UnityEngine;

[RequireComponent(typeof(Animator))]
public class PedestalButton : MonoBehaviour
{
    private Animator anim;
    private bool isHeld;


    void Awake()
    {
        anim = GetComponent<Animator>();
    }

    public void Press()
    {
        if (isHeld) return;
        isHeld = true;
        anim.SetBool("held", true);
    }

    public void StopPress()
    {
        if (!isHeld) return;
        isHeld = false;
        anim.SetBool("held", false);
    }
}

using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Manages a pedestal button that can be pressed by the player.
/// Handles the press animation, cooldown, and triggers an event upon activation.
/// </summary>
[RequireComponent(typeof(Animator))]
public class PedestalButton : MonoBehaviour
{
    private Animator anim;
    private bool inCooldown;
    private float cooldownTime = 1.5f;
    private float _currentCooldown;

    [Header("Events")] 
    public UnityEvent OnPressed;

    [Header("Audio")]
    [SerializeField] private SoundSource _pressSoundSource;

    void Awake()
    {
        anim = GetComponent<Animator>();
    }

    void Update()
    {
        if (inCooldown)
        {
            _currentCooldown -= Time.deltaTime;
            if (_currentCooldown <= 0)
            {
                inCooldown = false;
            }
        }
    }

    public void Press()
    {
        if (inCooldown) return;

        anim.SetBool("held", true);

        OnPressed?.Invoke();
        _pressSoundSource?.PlayOneShot();

        inCooldown = true;
        _currentCooldown = cooldownTime;
    }

    void LateUpdate()
    {
        if (inCooldown)
        {
            anim.SetBool("held", false);
        }
    }
}
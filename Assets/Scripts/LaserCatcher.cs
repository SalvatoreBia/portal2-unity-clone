using UnityEngine;
using UnityEngine.Events;

public class LaserCatcher : MonoBehaviour
{
    [Header("Settings")]
    [SerializeField] private float catchRadius = 0.05f;

    [Header("Events")]
    public UnityEvent OnActivated;
    public UnityEvent OnDeactivated;

    public float CatchRadius => catchRadius;

    private bool _isActive = false;
    private bool _wasActiveThisFrame = false;

    void LateUpdate()
    {
        if (_isActive && !_wasActiveThisFrame)
        {
            _isActive = false;
            OnDeactivated?.Invoke();
        }
        _wasActiveThisFrame = false;
    }

    public void SetActive(bool b)
    {
        _wasActiveThisFrame = b;
        if (b && !_isActive)
        {
            _isActive = true;
            OnActivated?.Invoke();
        }
    }

    public bool IsActive()
    {
        return _isActive;
    }
}

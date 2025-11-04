using Unity.VisualScripting;
using UnityEngine;

public class EmancipationGrill : MonoBehaviour
{
    [SerializeField] private bool enabledAtStart;

    private Renderer _renderer;
    private bool _enabled;

    void Start()
    {
        _renderer = GetComponent<Renderer>();
        _enabled = enabledAtStart;
        if (_enabled)
        {
            Enable();
        }
        else
        {
            Disable();
        }
    }

    void OnTriggerEnter(Collider other)
    {
        if (_enabled)
        {
            GameObject obj = other.gameObject;
            if (obj.name != "Player") Destroy(other.gameObject);

            PortalShooting ps = obj.GetComponent<PortalShooting>();
            ps.DestroyPortals();
        }
    }

    public void Enable()
    {
        _enabled = true;
        _renderer.enabled = true;

    }

    public void Disable()
    {
        _enabled = false;
        _renderer.enabled = false;
    }
}

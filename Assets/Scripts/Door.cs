using UnityEngine;

public class Door : MonoBehaviour
{
    private Renderer _thisRenderer;
    private Collider _thisCollider;

    void Start()
    {
        _thisRenderer = GetComponent<Renderer>();
        _thisCollider = GetComponent<Collider>();
    }

    public void Toggle(bool b)
    {
        Debug.Log(b);
        _thisRenderer.enabled = b;
        _thisCollider.enabled = b;
    }

    // Metodo per aprire la porta (disabilita renderer e collider)
    public void Open()
    {
        Toggle(false);
    }

    // Metodo per chiudere la porta (abilita renderer e collider)
    public void Close()
    {
        Toggle(true);
    }
}

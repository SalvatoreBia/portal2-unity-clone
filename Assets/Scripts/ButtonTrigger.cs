using UnityEngine;

[RequireComponent(typeof(Collider))]
public class ButtonTrigger : MonoBehaviour
{
    private PedestalButton pedestalButton;

    void Awake()
    {
        pedestalButton = GetComponentInParent<PedestalButton>();
        if (pedestalButton == null)
            Debug.LogError("PedestalButton not found in parent!");
    }

    public void Press()
    {
        pedestalButton.Press();
    }

    public void StopPress()
    {
        pedestalButton.StopPress();
    }
}

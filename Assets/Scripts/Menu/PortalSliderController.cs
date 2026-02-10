using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

/// <summary>
/// Enhances the Unity Slider component with Portal-themed hover and click effects.
/// Specifically modifies the handle image color based on interaction states.
/// </summary>
[RequireComponent(typeof(Slider))]
public class PortalSliderController : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
{
    private Slider _slider;
    private Image _handleImage;

    [Header("Handle Colors")]
    public Color32 handleIdle = new Color32(200, 200, 200, 255);
    public Color32 handleHover = new Color32(0, 180, 255, 255);
    public Color32 handlePressed = new Color32(255, 120, 0, 255);

    void Awake()
    {
        _slider = GetComponent<Slider>();
        
        if (_slider.handleRect != null)
        {
            _handleImage = _slider.handleRect.GetComponent<Image>();
        }

        UpdateColor(handleIdle);
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        UpdateColor(handleHover);
        PortalButtonController.TriggerHoverSound();
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        UpdateColor(handleIdle);
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        UpdateColor(handlePressed);
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        if (eventData.hovered.Contains(gameObject))
            UpdateColor(handleHover);
        else
            UpdateColor(handleIdle);

        PortalButtonController.TriggerClickSound();
    }

    private void UpdateColor(Color col)
    {
        if (_handleImage != null)
        {
            _handleImage.color = col;
        }
    }
}
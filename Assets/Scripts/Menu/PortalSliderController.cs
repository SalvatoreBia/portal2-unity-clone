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
    /// <summary>
    /// Reference to the Slider component.
    /// </summary>
    private Slider _slider;

    /// <summary>
    /// Reference to the Image component on the slider's handle.
    /// </summary>
    private Image _handleImage;

    [Header("Handle Colors")]
    /// <summary>
    /// Handle color when the slider is not being interacted with.
    /// </summary>
    public Color32 handleIdle = new Color32(200, 200, 200, 255);

    /// <summary>
    /// Handle color when the mouse is hovering over the slider.
    /// </summary>
    public Color32 handleHover = new Color32(0, 180, 255, 255);

    /// <summary>
    /// Handle color while the slider is being adjusted or clicked.
    /// </summary>
    public Color32 handlePressed = new Color32(255, 120, 0, 255);

    /// <summary>
    /// Initializes slider reference and identifies the handle image component.
    /// </summary>
    void Awake()
    {
        _slider = GetComponent<Slider>();
        
        if (_slider.handleRect != null)
        {
            _handleImage = _slider.handleRect.GetComponent<Image>();
        }

        UpdateColor(handleIdle);
    }

    /// <summary>
    /// Updates handle color and triggers global hover sound when mouse enters the slider area.
    /// </summary>
    public void OnPointerEnter(PointerEventData eventData)
    {
        UpdateColor(handleHover);
        PortalButtonController.TriggerHoverSound();
    }

    /// <summary>
    /// Resets handle color to idle when mouse leaves the slider area.
    /// </summary>
    public void OnPointerExit(PointerEventData eventData)
    {
        UpdateColor(handleIdle);
    }

    /// <summary>
    /// Changes handle color to pressed when the user clicks on the slider.
    /// </summary>
    public void OnPointerDown(PointerEventData eventData)
    {
        UpdateColor(handlePressed);
    }

    /// <summary>
    /// Restores correct color and triggers global click sound when the user releases the slider.
    /// </summary>
    public void OnPointerUp(PointerEventData eventData)
    {
        if (eventData.hovered.Contains(gameObject))
            UpdateColor(handleHover);
        else
            UpdateColor(handleIdle);

        PortalButtonController.TriggerClickSound();
    }

    /// <summary>
    /// Internal helper to update the handle image color if it exists.
    /// </summary>
    /// <param name="col">Target color for the handle.</param>
    private void UpdateColor(Color col)
    {
        if (_handleImage != null)
        {
            _handleImage.color = col;
        }
    }
}
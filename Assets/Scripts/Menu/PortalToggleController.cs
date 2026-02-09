using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;

/// <summary>
/// Custom Toggle controller that applies Portal-themed visual styles.
/// Manages color transitions for background and text, as well as scale effects.
/// </summary>
public class PortalToggleController : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler, IPointerClickHandler
{
    /// <summary>
    /// Reference to the text label of the toggle.
    /// </summary>
    private TMP_Text _toggleText;

    /// <summary>
    /// Reference to the background image component of the toggle.
    /// </summary>
    private Image _backgroundImage;

    /// <summary>
    /// Reference to the Unity Toggle component.
    /// </summary>
    private Toggle _toggle;

    /// <summary>
    /// Stores the original scale of the toggle for consistent scaling transitions.
    /// </summary>
    private Vector3 _baseScale;

    [Header("Background Colors")]
    /// <summary>
    /// Background color when the toggle is idle.
    /// </summary>
    public Color32 bgIdle = new Color32(45, 45, 45, 255);     

    /// <summary>
    /// Background color when the mouse is hovering over the toggle.
    /// </summary>
    public Color32 bgHover = new Color32(65, 65, 65, 255);    

    /// <summary>
    /// Background color while the toggle is being pressed.
    /// </summary>
    public Color32 bgPressed = new Color32(200, 200, 200, 255); 

    [Header("Text Colors")]
    /// <summary>
    /// Text color when the toggle is idle.
    /// </summary>
    public Color32 textIdle = new Color32(200, 200, 200, 255);

    /// <summary>
    /// Text color when the mouse is hovering over the toggle.
    /// </summary>
    public Color32 textHover = new Color32(0, 180, 255, 255);

    /// <summary>
    /// Text color while the toggle is being pressed.
    /// </summary>
    public Color32 textPressed = new Color32(255, 120, 0, 255);

    [Header("Settings")]
    /// <summary>
    /// Scale factor applied to the toggle while it is being pressed.
    /// </summary>
    [Range(0.7f, 1.0f)] public float pressMultiplier = 0.92f;

    /// <summary>
    /// Initializes references and identifies the background image to be stylized.
    /// </summary>
    void Awake()
    {
        _toggle = GetComponent<Toggle>();
        _toggleText = GetComponentInChildren<TMP_Text>();
        
        if (_toggle != null && _toggle.targetGraphic != null)
        {
            _backgroundImage = _toggle.targetGraphic as Image;
        }
        
        if (_backgroundImage == null)
            _backgroundImage = GetComponentInChildren<Image>();

        _baseScale = transform.localScale; 
        
        ApplyState(bgIdle, textIdle);
    }

    /// <summary>
    /// Resets scale and visual state when the component is enabled.
    /// </summary>
    void OnEnable()
    {
        transform.localScale = _baseScale;
        ApplyState(bgIdle, textIdle);
    }

    /// <summary>
    /// Applies hover visuals and triggers global hover sound when mouse enters the toggle area.
    /// </summary>
    public void OnPointerEnter(PointerEventData eventData)
    {
        ApplyState(bgHover, textHover);
        PortalButtonController.TriggerHoverSound();
    }

    /// <summary>
    /// Resets visuals and scale when mouse leaves the toggle area.
    /// </summary>
    public void OnPointerExit(PointerEventData eventData)
    {
        ApplyState(bgIdle, textIdle);
        transform.localScale = _baseScale;
    }

    /// <summary>
    /// Applies pressed state visuals and reduces scale on mouse down.
    /// </summary>
    public void OnPointerDown(PointerEventData eventData)
    {
        ApplyState(bgPressed, textPressed);
        transform.localScale = _baseScale * pressMultiplier;
    }

    /// <summary>
    /// Triggers global click sound when the toggle is clicked.
    /// </summary>
    public void OnPointerClick(PointerEventData eventData)
    {
        PortalButtonController.TriggerClickSound();
    }

    /// <summary>
    /// Restores scale and handles logic for hover vs idle states on mouse up.
    /// </summary>
    public void OnPointerUp(PointerEventData eventData)
    {
        transform.localScale = _baseScale;
        
        if (eventData.hovered.Contains(gameObject))
            ApplyState(bgHover, textHover);
        else
            ApplyState(bgIdle, textIdle);
    }

    /// <summary>
    /// Helper method to set the color of both the background image and label text.
    /// </summary>
    /// <param name="bCol">Background color.</param>
    /// <param name="tCol">Text color.</param>
    private void ApplyState(Color bCol, Color tCol)
    {
        if (_backgroundImage != null) _backgroundImage.color = bCol;
        if (_toggleText != null) _toggleText.color = tCol;
    }
}
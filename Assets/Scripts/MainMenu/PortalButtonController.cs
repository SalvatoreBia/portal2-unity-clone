using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;

/// <summary>
/// Custom UI Button controller that mimics the visual style of Portal menu buttons.
/// Handles hover, click, and disabled states with scale and color transitions.
/// </summary>
public class PortalButtonController : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
{
    /// <summary>
    /// Reference to the text component on the button.
    /// </summary>
    private TMP_Text _buttonText;

    /// <summary>
    /// Reference to the image component on the button.
    /// </summary>
    private Image _buttonImage;

    /// <summary>
    /// Stores the original scale of the button for consistent scaling transitions.
    /// </summary>
    private Vector3 _baseScale;

    [Header("Background Colors")]
    /// <summary>
    /// Background color when the button is in an idle state.
    /// </summary>
    public Color32 bgIdle = new Color32(45, 45, 45, 255);     

    /// <summary>
    /// Background color when the mouse is hovering over the button.
    /// </summary>
    public Color32 bgHover = new Color32(65, 65, 65, 255);    

    /// <summary>
    /// Background color while the button is being pressed.
    /// </summary>
    public Color32 bgPressed = new Color32(200, 200, 200, 255); 

    [Header("Text Colors")]
    /// <summary>
    /// Text color when the button is in an idle state.
    /// </summary>
    public Color32 textIdle = new Color32(200, 200, 200, 255);

    /// <summary>
    /// Text color when the mouse is hovering over the button.
    /// </summary>
    public Color32 textHover = new Color32(0, 180, 255, 255);

    /// <summary>
    /// Text color while the button is being pressed.
    /// </summary>
    public Color32 textPressed = new Color32(255, 120, 0, 255);

    [Header("Settings")]
    /// <summary>
    /// Scale factor applied to the button while it is being pressed.
    /// </summary>
    [Range(0.7f, 1.0f)] public float pressMultiplier = 0.92f;

    /// <summary>
    /// Global event triggered when any PortalButton is hovered.
    /// </summary>
    public static event System.Action OnHoverSound;

    /// <summary>
    /// Global event triggered when any PortalButton is clicked.
    /// </summary>
    public static event System.Action OnClickSound;

    /// <summary>
    /// Static helper to trigger the hover sound from other UI components.
    /// </summary>
    public static void TriggerHoverSound() => OnHoverSound?.Invoke();

    /// <summary>
    /// Static helper to trigger the click sound from other UI components.
    /// </summary>
    public static void TriggerClickSound() => OnClickSound?.Invoke();

    [Header("Disabled Colors")]
    /// <summary>
    /// Background color when the button is not interactable.
    /// </summary>
    public Color32 bgDisabled = new Color32(80, 80, 80, 255);

    /// <summary>
    /// Text color when the button is not interactable.
    /// </summary>
    public Color32 textDisabled = new Color32(120, 120, 120, 255);

    /// <summary>
    /// Scale factor applied to the button when it is disabled.
    /// </summary>
    [Range(0.1f, 1.0f)] public float disabledScaleMultiplier = 0.85f;

    /// <summary>
    /// Reference to the Unity Button component.
    /// </summary>
    private Button _button;

    /// <summary>
    /// Tracks the interactable state from the previous frame to detect changes.
    /// </summary>
    private bool _wasInteractable = true;

    /// <summary>
    /// Initializes references and stores the initial scale on wake.
    /// </summary>
    void Awake()
    {
        _buttonText = GetComponentInChildren<TMP_Text>();
        _buttonImage = GetComponent<Image>();
        _button = GetComponent<Button>();
        _baseScale = transform.localScale; 
        
        UpdateVisualState();
    }

    /// <summary>
    /// Resets visual state when the component is enabled.
    /// </summary>
    void OnEnable()
    {
        transform.localScale = _baseScale;
        if (_button != null) _wasInteractable = _button.interactable;
        UpdateVisualState();
    }

    /// <summary>
    /// Monitors the interactable state of the button and updates visuals accordingly.
    /// </summary>
    void Update()
    {
        if (_button != null && _button.interactable != _wasInteractable)
        {
            _wasInteractable = _button.interactable;
            UpdateVisualState();
        }
    }

    /// <summary>
    /// Applies the correct color and scale based on whether the button is currently enabled.
    /// </summary>
    private void UpdateVisualState()
    {
        if (_button != null && !_button.interactable)
        {
            ApplyState(bgDisabled, textDisabled);
            transform.localScale = _baseScale * disabledScaleMultiplier;
        }
        else
        {
            ApplyState(bgIdle, textIdle);
            transform.localScale = _baseScale;
        }
    }

    /// <summary>
    /// Handles visual transition and audio trigger when mouse enters the button area.
    /// </summary>
    public void OnPointerEnter(PointerEventData eventData)
    {
        if (_button != null && !_button.interactable) return;

        ApplyState(bgHover, textHover);
        OnHoverSound?.Invoke();
    }

    /// <summary>
    /// Resets visual state when mouse leaves the button area.
    /// </summary>
    public void OnPointerExit(PointerEventData eventData)
    {
        if (_button != null && !_button.interactable) return;

        ApplyState(bgIdle, textIdle);
        transform.localScale = _baseScale;
    }

    /// <summary>
    /// Applies the pressed state visuals and triggers click sound on mouse down.
    /// </summary>
    public void OnPointerDown(PointerEventData eventData)
    {
        if (_button != null && !_button.interactable) return;

        ApplyState(bgPressed, textPressed);
        transform.localScale = _baseScale * pressMultiplier;
        OnClickSound?.Invoke();
    }

    /// <summary>
    /// Restores scale and handles logic for hover vs idle states on mouse up.
    /// </summary>
    public void OnPointerUp(PointerEventData eventData)
    {
        if (_button != null && !_button.interactable) return;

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
        if (_buttonImage != null) _buttonImage.color = bCol;
        if (_buttonText != null) _buttonText.color = tCol;
    }
}
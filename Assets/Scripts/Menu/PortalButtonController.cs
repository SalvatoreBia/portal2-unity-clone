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
    private TMP_Text _buttonText;
    private Image _buttonImage;
    private Vector3 _baseScale;

    [Header("Background Colors")]
    public Color32 bgIdle = new Color32(45, 45, 45, 255);     
    public Color32 bgHover = new Color32(65, 65, 65, 255);    
    public Color32 bgPressed = new Color32(200, 200, 200, 255); 

    [Header("Text Colors")]
    public Color32 textIdle = new Color32(200, 200, 200, 255);
    public Color32 textHover = new Color32(0, 180, 255, 255);
    public Color32 textPressed = new Color32(255, 120, 0, 255);

    [Header("Settings")]
    [Range(0.7f, 1.0f)] public float pressMultiplier = 0.92f;

    public static event System.Action OnHoverSound;
    public static event System.Action OnClickSound;

    public static void TriggerHoverSound() => OnHoverSound?.Invoke();
    public static void TriggerClickSound() => OnClickSound?.Invoke();

    [Header("Disabled Colors")]
    public Color32 bgDisabled = new Color32(80, 80, 80, 255);
    public Color32 textDisabled = new Color32(120, 120, 120, 255);
    [Range(0.1f, 1.0f)] public float disabledScaleMultiplier = 0.85f;

    private Button _button;
    private bool _wasInteractable = true;

    void Awake()
    {
        _buttonText = GetComponentInChildren<TMP_Text>();
        _buttonImage = GetComponent<Image>();
        _button = GetComponent<Button>();
        _baseScale = transform.localScale; 
        
        UpdateVisualState();
    }

    void OnEnable()
    {
        transform.localScale = _baseScale;
        if (_button != null) _wasInteractable = _button.interactable;
        UpdateVisualState();
    }

    void Update()
    {
        if (_button != null && _button.interactable != _wasInteractable)
        {
            _wasInteractable = _button.interactable;
            UpdateVisualState();
        }
    }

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

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (_button != null && !_button.interactable) return;

        ApplyState(bgHover, textHover);
        OnHoverSound?.Invoke();
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (_button != null && !_button.interactable) return;

        ApplyState(bgIdle, textIdle);
        transform.localScale = _baseScale;
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (_button != null && !_button.interactable) return;

        ApplyState(bgPressed, textPressed);
        transform.localScale = _baseScale * pressMultiplier;
        OnClickSound?.Invoke();
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        if (_button != null && !_button.interactable) return;

        transform.localScale = _baseScale;
        
        if (eventData.hovered.Contains(gameObject))
            ApplyState(bgHover, textHover);
        else
            ApplyState(bgIdle, textIdle);
    }

    private void ApplyState(Color bCol, Color tCol)
    {
        if (_buttonImage != null) _buttonImage.color = bCol;
        if (_buttonText != null) _buttonText.color = tCol;
    }
}
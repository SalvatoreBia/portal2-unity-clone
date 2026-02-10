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
    private TMP_Text _toggleText;
    private Image _backgroundImage;
    private Toggle _toggle;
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

    void OnEnable()
    {
        transform.localScale = _baseScale;
        ApplyState(bgIdle, textIdle);
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        ApplyState(bgHover, textHover);
        PortalButtonController.TriggerHoverSound();
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        ApplyState(bgIdle, textIdle);
        transform.localScale = _baseScale;
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        ApplyState(bgPressed, textPressed);
        transform.localScale = _baseScale * pressMultiplier;
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        PortalButtonController.TriggerClickSound();
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        transform.localScale = _baseScale;
        
        if (eventData.hovered.Contains(gameObject))
            ApplyState(bgHover, textHover);
        else
            ApplyState(bgIdle, textIdle);
    }

    private void ApplyState(Color bCol, Color tCol)
    {
        if (_backgroundImage != null) _backgroundImage.color = bCol;
        if (_toggleText != null) _toggleText.color = tCol;
    }
}
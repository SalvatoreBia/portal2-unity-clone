using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

[RequireComponent(typeof(Toggle))]
public class PortalToggleController : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    private Toggle _toggle;
    private Image _bgImage;
    private Image _checkmarkImage;

    [Header("Background (Hover)")]
    public Color32 bgIdle = new Color32(45, 45, 45, 255);
    public Color32 bgHover = new Color32(65, 65, 65, 255);

    [Header("Checkmark (Stato)")]
    public Color32 checkActive = new Color32(0, 180, 255, 255); // Blu Portal
    public Color32 checkDisabled = new Color32(100, 100, 100, 255); // Grigio spento

    void Awake()
    {
        _toggle = GetComponent<Toggle>();

        // Trova i riferimenti in base alla tua gerarchia
        Transform bgTransform = transform.Find("Background");
        if (bgTransform != null) _bgImage = bgTransform.GetComponent<Image>();

        Transform checkTransform = transform.Find("Checkmark");
        if (checkTransform != null) _checkmarkImage = checkTransform.GetComponent<Image>();

        // Inizializzazione
        if (_bgImage != null) _bgImage.color = bgIdle;
        UpdateVisuals(_toggle.isOn);

        // Ascolta il cambio di stato
        _toggle.onValueChanged.AddListener(UpdateVisuals);
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (_bgImage != null) _bgImage.color = bgHover;
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (_bgImage != null) _bgImage.color = bgIdle;
    }

    private void UpdateVisuals(bool isOn)
    {
        if (_checkmarkImage != null)
        {
            _checkmarkImage.color = isOn ? checkActive : checkDisabled;
        }
    }
}
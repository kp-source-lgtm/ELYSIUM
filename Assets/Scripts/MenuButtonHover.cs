using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Grows and brightens a menu button while it is hovered or selected (mouse, keyboard or gamepad).
[RequireComponent(typeof(Image))]
public class MenuButtonHover : MonoBehaviour,
    IPointerEnterHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler
{
    [SerializeField] private float hoverScale = 1.12f;
    [SerializeField] private float speed = 12f;
    [SerializeField] private Color idleColor = new Color(0.85f, 0.85f, 0.85f, 1f);
    [SerializeField] private Color hoverColor = Color.white;

    private Image image;
    private bool highlighted;

    private void Awake()
    {
        image = GetComponent<Image>();
        image.color = idleColor;
    }

    private void OnDisable()
    {
        highlighted = false;
        transform.localScale = Vector3.one;
        if (image != null) image.color = idleColor;
    }

    private void Update()
    {
        float t = 1f - Mathf.Exp(-speed * Time.unscaledDeltaTime);
        Vector3 targetScale = Vector3.one * (highlighted ? hoverScale : 1f);
        transform.localScale = Vector3.Lerp(transform.localScale, targetScale, t);
        image.color = Color.Lerp(image.color, highlighted ? hoverColor : idleColor, t);
    }

    public void OnPointerEnter(PointerEventData eventData) => highlighted = true;
    public void OnPointerExit(PointerEventData eventData) => highlighted = false;
    public void OnSelect(BaseEventData eventData) => highlighted = true;
    public void OnDeselect(BaseEventData eventData) => highlighted = false;
}

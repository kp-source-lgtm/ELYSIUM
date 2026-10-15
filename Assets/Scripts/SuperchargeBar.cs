using UnityEngine;
using UnityEngine.UI;

public class SuperchargeBar : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Supercharge supercharge;

    [Header("Layout")]
    [SerializeField] private float barWidth = 320f;
    [SerializeField] private float barHeight = 22f;
    [SerializeField] private Vector2 screenOffset = new Vector2(36f, -72f);

    [Header("Colors")]
    [SerializeField] private Color backgroundColor = new Color(0.08f, 0.08f, 0.08f, 0.8f);
    [SerializeField] private Color chargingColor = new Color(0.92f, 0.62f, 0.16f, 1f);
    [SerializeField] private Color readyColor = new Color(1f, 0.86f, 0.28f, 1f);

    private Image fillImage;
    private Text chargeLabel;
    private Canvas canvas;
    private PlayerController playerController;

    private void Awake()
    {
        if (supercharge == null)
            supercharge = GetComponent<Supercharge>();

        if (supercharge != null)
            playerController = supercharge.GetComponentInParent<PlayerController>();

        BuildUserInterface();
    }

    private void LateUpdate()
    {
        bool visible = (playerController == null || playerController.InCombat)
            && (supercharge == null || supercharge.SuperchargeUnlocked);

        if (canvas.enabled != visible)
            canvas.enabled = visible;
    }

    private void OnEnable()
    {
        if (supercharge == null)
            return;

        supercharge.ChargeChanged += HandleChargeChanged;
        HandleChargeChanged(supercharge.CurrentCharge, supercharge.MaximumCharge);
    }

    private void OnDisable()
    {
        if (supercharge != null)
            supercharge.ChargeChanged -= HandleChargeChanged;
    }

    private void HandleChargeChanged(float currentCharge, float maximumCharge)
    {
        float normalizedCharge =
            maximumCharge > 0f
                ? Mathf.Clamp01(currentCharge / maximumCharge)
                : 0f;

        if (fillImage != null)
        {
            fillImage.fillAmount = normalizedCharge;
            fillImage.color = supercharge != null && supercharge.IsFullyCharged
                ? readyColor
                : chargingColor;
        }

        if (chargeLabel != null)
        {
            chargeLabel.text =
                supercharge != null && supercharge.IsFullyCharged
                    ? "SUPER READY"
                    : "SUPER";
        }
    }

    private void BuildUserInterface()
    {
        Sprite whiteSprite = CreateWhiteSprite();

        GameObject canvasObject = new GameObject(
            "SuperchargeBarCanvas",
            typeof(Canvas),
            typeof(CanvasScaler)
        );
        canvasObject.transform.SetParent(transform, false);

        canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 101;

        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        RectTransform root = CreateRect("SuperchargeBar", canvasObject.transform);
        root.anchorMin = new Vector2(0f, 1f);
        root.anchorMax = new Vector2(0f, 1f);
        root.pivot = new Vector2(0f, 1f);
        root.anchoredPosition = screenOffset;
        root.sizeDelta = new Vector2(barWidth, barHeight);

        Image background = CreateImage("Background", root, whiteSprite, backgroundColor);
        StretchToParent(background.rectTransform, Vector2.zero);

        Image fill = CreateImage("Fill", root, whiteSprite, chargingColor);
        StretchToParent(fill.rectTransform, new Vector2(4f, 4f));
        fill.type = Image.Type.Filled;
        fill.fillMethod = Image.FillMethod.Horizontal;
        fill.fillOrigin = (int)Image.OriginHorizontal.Left;
        fill.fillAmount = 0f;
        fillImage = fill;

        Text label = CreateLabel("Label", root);
        StretchToParent(label.rectTransform, Vector2.zero);
        chargeLabel = label;
    }

    private static Image CreateImage(
        string objectName,
        Transform parent,
        Sprite sprite,
        Color color)
    {
        GameObject imageObject = new GameObject(objectName, typeof(Image));
        imageObject.transform.SetParent(parent, false);

        Image image = imageObject.GetComponent<Image>();
        image.sprite = sprite;
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    private static Text CreateLabel(string objectName, Transform parent)
    {
        GameObject labelObject = new GameObject(objectName, typeof(Text));
        labelObject.transform.SetParent(parent, false);

        Text label = labelObject.GetComponent<Text>();
        label.font = ResolveUiFont();
        label.fontSize = 14;
        label.alignment = TextAnchor.MiddleCenter;
        label.color = Color.white;
        label.raycastTarget = false;
        label.text = "SUPER";
        return label;
    }

    private static RectTransform CreateRect(string objectName, Transform parent)
    {
        GameObject rectObject = new GameObject(objectName, typeof(RectTransform));
        rectObject.transform.SetParent(parent, false);
        return rectObject.GetComponent<RectTransform>();
    }

    private static void StretchToParent(RectTransform rect, Vector2 padding)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = padding;
        rect.offsetMax = -padding;
    }

    private static Sprite CreateWhiteSprite()
    {
        return Sprite.Create(
            Texture2D.whiteTexture,
            new Rect(0f, 0f, 1f, 1f),
            new Vector2(0.5f, 0.5f),
            1f
        );
    }

    private static Font ResolveUiFont()
    {
        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        if (font == null)
            font = Resources.GetBuiltinResource<Font>("Arial.ttf");

        return font;
    }
}

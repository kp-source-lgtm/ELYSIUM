using UnityEngine;
using UnityEngine.UI;

public class PlayerHealthBar : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Health health;

    [Header("Layout")]
    [SerializeField] private float barWidth = 320f;
    [SerializeField] private float barHeight = 28f;
    [SerializeField] private Vector2 screenOffset = new Vector2(36f, -36f);

    [Header("Colors")]
    [SerializeField] private Color backgroundColor = new Color(0.08f, 0.08f, 0.08f, 0.8f);
    [SerializeField] private Color fullHealthColor = new Color(0.28f, 0.78f, 0.36f, 1f);
    [SerializeField] private Color lowHealthColor = new Color(0.82f, 0.18f, 0.18f, 1f);

    private Image fillImage;
    private Text healthLabel;
    private Canvas canvas;
    private PlayerController playerController;

    private void Awake()
    {
        if (health == null)
            health = GetComponent<Health>();

        if (health != null)
            playerController = health.GetComponentInParent<PlayerController>();

        BuildUserInterface();
    }

    private void LateUpdate()
    {
        bool visible = playerController == null || playerController.InCombat;

        if (canvas.enabled != visible)
            canvas.enabled = visible;
    }

    private void OnEnable()
    {
        if (health == null)
            return;

        health.HealthChanged += HandleHealthChanged;
        HandleHealthChanged(health.CurrentHealth, health.MaximumHealth);
    }

    private void OnDisable()
    {
        if (health != null)
            health.HealthChanged -= HandleHealthChanged;
    }

    private void HandleHealthChanged(int currentHealth, int maximumHealth)
    {
        float normalizedHealth =
            maximumHealth > 0
                ? (float)currentHealth / maximumHealth
                : 0f;

        if (fillImage != null)
        {
            fillImage.fillAmount = normalizedHealth;
            fillImage.color = Color.Lerp(
                lowHealthColor,
                fullHealthColor,
                normalizedHealth
            );
        }

        if (healthLabel != null)
        {
            healthLabel.text =
                $"{currentHealth} / {maximumHealth}";
        }
    }

    private void BuildUserInterface()
    {
        Sprite whiteSprite = CreateWhiteSprite();

        GameObject canvasObject = new GameObject(
            "PlayerHealthBarCanvas",
            typeof(Canvas),
            typeof(CanvasScaler)
        );
        canvasObject.transform.SetParent(transform, false);

        canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;

        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        RectTransform root = CreateRect(
            "HealthBar",
            canvasObject.transform
        );
        root.anchorMin = new Vector2(0f, 1f);
        root.anchorMax = new Vector2(0f, 1f);
        root.pivot = new Vector2(0f, 1f);
        root.anchoredPosition = screenOffset;
        root.sizeDelta = new Vector2(barWidth, barHeight);

        Image background = CreateImage(
            "Background",
            root,
            whiteSprite,
            backgroundColor
        );
        StretchToParent(background.rectTransform, Vector2.zero);

        Image fill = CreateImage(
            "Fill",
            root,
            whiteSprite,
            fullHealthColor
        );
        StretchToParent(fill.rectTransform, new Vector2(4f, 4f));
        fill.type = Image.Type.Filled;
        fill.fillMethod = Image.FillMethod.Horizontal;
        fill.fillOrigin = (int)Image.OriginHorizontal.Left;
        fill.fillAmount = 1f;
        fillImage = fill;

        Text label = CreateLabel("Label", root);
        StretchToParent(label.rectTransform, Vector2.zero);
        healthLabel = label;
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
        label.fontSize = 16;
        label.alignment = TextAnchor.MiddleCenter;
        label.color = Color.white;
        label.raycastTarget = false;
        label.text = string.Empty;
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

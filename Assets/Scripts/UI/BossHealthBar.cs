using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class BossHealthBar : MonoBehaviour
{
    private const string BossName = "The Heart";
    private const float BottomMargin = 56f;
    private const float WidthFraction = 0.5f;
    private const float BarThickness = 12f;
    private const float TextHeight = 26f;
    private const float TextSize = 21f;
    private const float FadeInSpeed = 3f;
    private const float FadeOutSpeed = 1.5f;
    private const float HideDelay = 1.5f;
    private const float ShakeDuration = 0.3f;
    private const float ShakeStrength = 6f;
    private const float TrailDelay = 0.4f;
    private const float TrailSpeed = 0.6f;

    private static readonly Color TrackColor = new Color(0f, 0f, 0f, 0.4f);
    private static readonly Color FillColor = new Color(1f, 0.4f, 0.12f, 1f);
    private static readonly Color TrailColor = new Color(0.95f, 0.26f, 0.24f, 0.75f);
    private static readonly Color TextOutlineColor = new Color(0f, 0f, 0f, 0.85f);
    private static readonly Color ValueColor = new Color(1f, 1f, 1f, 0.92f);
    private const string NameColorHex = "#FFFFFFCC";

    private Health health;
    private Canvas canvas;
    private CanvasGroup group;
    private RectTransform barRoot;
    private Image fill;
    private Image trail;
    private TextMeshProUGUI label;
    private Sprite whiteSprite;

    private float shownHealth = -1f;
    private float trailAmount = 1f;
    private float trailDelayTimer;
    private float shakeTimer;
    private float hideTimer;
    private bool dying;
    private bool subscribed;

    private void Awake()
    {
        health = GetComponentInChildren<Health>();
        Build();
    }

    private void Start()
    {
        if (health == null)
            return;

        health.HealthChanged += HandleHealthChanged;
        subscribed = true;
        HandleHealthChanged(health.CurrentHealth, health.MaximumHealth);
    }

    private void OnDestroy()
    {
        if (subscribed && health != null)
            health.HealthChanged -= HandleHealthChanged;

        if (canvas != null)
            Destroy(canvas.gameObject);
    }

    private void LateUpdate()
    {
        float deltaTime = Time.unscaledDeltaTime;

        if (dying)
            hideTimer -= deltaTime;

        bool visible = subscribed && (!dying || hideTimer > 0f);

        float target = visible ? 1f : 0f;
        group.alpha = Mathf.MoveTowards(group.alpha, target, (visible ? FadeInSpeed : FadeOutSpeed) * deltaTime);

        if (trailDelayTimer > 0f)
            trailDelayTimer -= deltaTime;
        else if (trailAmount > fill.fillAmount)
            trailAmount = Mathf.Max(fill.fillAmount, trailAmount - TrailSpeed * deltaTime);

        trail.fillAmount = trailAmount;

        shakeTimer = Mathf.Max(shakeTimer - deltaTime, 0f);
        Vector2 shake = shakeTimer > 0f
            ? Random.insideUnitCircle * ShakeStrength * (shakeTimer / ShakeDuration)
            : Vector2.zero;
        barRoot.anchoredPosition = new Vector2(0f, BottomMargin) + shake;

        bool anyVisible = group.alpha > 0.001f;
        if (canvas.enabled != anyVisible)
            canvas.enabled = anyVisible;
    }

    private void HandleHealthChanged(int currentHealth, int maximumHealth)
    {
        float normalized = maximumHealth > 0 ? Mathf.Clamp01((float)currentHealth / maximumHealth) : 0f;

        if (shownHealth >= 0f && normalized < shownHealth)
        {
            shakeTimer = ShakeDuration;
            trailDelayTimer = TrailDelay;
            trailAmount = Mathf.Max(trailAmount, shownHealth);
        }
        else
        {
            trailAmount = normalized;
        }

        shownHealth = normalized;

        if (currentHealth <= 0 && !dying)
        {
            dying = true;
            hideTimer = HideDelay;
        }

        if (fill == null)
            return;

        fill.fillAmount = normalized;
        trail.fillAmount = trailAmount;

        int percent = currentHealth > 0 ? Mathf.Max(1, Mathf.CeilToInt(normalized * 100f)) : 0;
        label.text = percent + "%   <color=" + NameColorHex + ">" + BossName + "</color>";
    }

    private void Build()
    {
        TMP_FontAsset font = GameFont.Gameplay;

        whiteSprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0f, 0f, 1f, 1f), new Vector2(0.5f, 0.5f), 1f);

        GameObject canvasObject = new GameObject("BossHealthCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(CanvasGroup));
        canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;

        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        group = canvasObject.GetComponent<CanvasGroup>();
        group.alpha = 0f;
        group.interactable = false;
        group.blocksRaycasts = false;

        barRoot = CreateRect("Boss Bar", canvasObject.transform);
        barRoot.anchorMin = new Vector2(0.5f - WidthFraction * 0.5f, 0f);
        barRoot.anchorMax = new Vector2(0.5f + WidthFraction * 0.5f, 0f);
        barRoot.pivot = new Vector2(0.5f, 0f);
        barRoot.sizeDelta = new Vector2(0f, TextHeight + BarThickness + 4f);
        barRoot.anchoredPosition = new Vector2(0f, BottomMargin);

        GameObject textObject = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
        textObject.transform.SetParent(barRoot, false);
        label = textObject.GetComponent<TextMeshProUGUI>();
        if (font != null)
            label.font = font;
        label.fontSize = TextSize;
        label.fontStyle = font != null ? FontStyles.Normal : FontStyles.Bold;
        label.color = ValueColor;
        label.alignment = TextAlignmentOptions.BottomLeft;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.overflowMode = TextOverflowModes.Overflow;
        label.richText = true;
        label.characterSpacing = 4f;
        label.raycastTarget = false;
        label.outlineWidth = 0.28f;
        label.outlineColor = TextOutlineColor;

        RectTransform labelRect = label.rectTransform;
        labelRect.anchorMin = new Vector2(0f, 1f);
        labelRect.anchorMax = new Vector2(1f, 1f);
        labelRect.pivot = new Vector2(0.5f, 1f);
        labelRect.sizeDelta = new Vector2(0f, TextHeight);
        labelRect.anchoredPosition = Vector2.zero;

        RectTransform bar = CreateRect("Bar", barRoot);
        bar.anchorMin = new Vector2(0f, 0f);
        bar.anchorMax = new Vector2(1f, 0f);
        bar.pivot = new Vector2(0f, 0f);
        bar.sizeDelta = new Vector2(0f, BarThickness);
        bar.anchoredPosition = Vector2.zero;

        Image track = CreateImage("Track", bar, TrackColor);
        Stretch(track.rectTransform);

        trail = CreateImage("Trail", bar, TrailColor);
        Stretch(trail.rectTransform);
        MakeFilled(trail);

        fill = CreateImage("Fill", bar, FillColor);
        Stretch(fill.rectTransform);
        MakeFilled(fill);
    }

    private Image CreateImage(string objectName, Transform parent, Color color)
    {
        GameObject imageObject = new GameObject(objectName, typeof(Image));
        imageObject.transform.SetParent(parent, false);

        Image image = imageObject.GetComponent<Image>();
        image.sprite = whiteSprite;
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    private static void MakeFilled(Image image)
    {
        image.type = Image.Type.Filled;
        image.fillMethod = Image.FillMethod.Horizontal;
        image.fillOrigin = (int)Image.OriginHorizontal.Left;
        image.fillAmount = 1f;
    }

    private static RectTransform CreateRect(string objectName, Transform parent)
    {
        GameObject rectObject = new GameObject(objectName, typeof(RectTransform));
        rectObject.transform.SetParent(parent, false);
        return rectObject.GetComponent<RectTransform>();
    }

    private static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }
}

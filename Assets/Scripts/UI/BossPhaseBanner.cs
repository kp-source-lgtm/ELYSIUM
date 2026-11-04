using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Cinematic "PHASE II / FRACTURE" banner. Call BossPhaseBanner.Show(...) from anywhere;
// a single persistent overlay is built lazily and reused. Runs on unscaled time.
public class BossPhaseBanner : MonoBehaviour
{
    private const int SortingOrder = 200;

    private const float FlashAlpha = 0.35f;
    private const float FlashDuration = 0.4f;
    private const float BarsIn = 0.3f;
    private const float LinesStart = 0.05f;
    private const float LinesDuration = 0.35f;
    private const float LabelStart = 0.2f;
    private const float LabelDuration = 0.3f;
    private const float TitleStart = 0.35f;
    private const float TitleCharInterval = 0.065f;
    private const float FadeOutStart = 2.0f;
    private const float FadeOutDuration = 0.6f;
    private const float TotalDuration = FadeOutStart + FadeOutDuration;
    private const float StepRate = 20f;

    private const float LineWidth = 980f;
    private const float LineThickness = 3f;
    private const float LineGap = 74f;
    private const float LetterboxHeight = 86f;
    private const float LabelSize = 26f;
    private const float TitleSize = 92f;
    private const float LabelSpacingStart = 60f;
    private const float LabelSpacingEnd = 28f;

    private const string GlitchChars = "#%&@$*+=/?!01X";

    private static readonly Color OutlineColor = new Color(0f, 0f, 0f, 0.9f);
    private static readonly Color BackdropColor = new Color(0f, 0f, 0f, 0.55f);
    private static readonly Color LetterboxColor = new Color(0f, 0f, 0f, 0.85f);

    private static BossPhaseBanner instance;

    private Canvas canvas;
    private CanvasGroup group;
    private Sprite whiteSprite;
    private Image flash;
    private Image backdrop;
    private RectTransform topBar;
    private RectTransform bottomBar;
    private RectTransform topLine;
    private RectTransform bottomLine;
    private Image topLineImage;
    private Image bottomLineImage;
    private TextMeshProUGUI label;
    private TextMeshProUGUI title;
    private RectTransform titleRect;

    private readonly StringBuilder builder = new StringBuilder(64);
    private string titleText = string.Empty;
    private Color accent = Color.white;
    private float timer = -1f;

    public static bool IsShowing => instance != null && instance.timer >= 0f;

    public static void Show(string phaseLabel, string title, Color accent)
    {
        if (instance == null)
        {
            GameObject host = new GameObject("BossPhaseBanner");
            DontDestroyOnLoad(host);
            instance = host.AddComponent<BossPhaseBanner>();
            instance.Build();
        }

        instance.Begin(phaseLabel ?? string.Empty, title ?? string.Empty, accent);
    }

    private void OnDestroy()
    {
        if (instance == this)
            instance = null;

        if (canvas != null)
            Destroy(canvas.gameObject);

        if (whiteSprite != null)
            Destroy(whiteSprite);
    }

    private void Begin(string phaseLabel, string titleValue, Color accentColor)
    {
        accent = accentColor;
        titleText = titleValue.ToUpperInvariant();
        label.text = phaseLabel.ToUpperInvariant();
        timer = 0f;

        Color lineColor = Color.Lerp(accent, Color.white, 0.25f);
        topLineImage.color = lineColor;
        bottomLineImage.color = lineColor;
        label.color = Color.Lerp(accent, Color.white, 0.35f);

        canvas.enabled = true;
        Apply(0f);
    }

    private void Update()
    {
        if (timer < 0f)
            return;

        timer += Time.unscaledDeltaTime;
        if (timer >= TotalDuration)
        {
            timer = -1f;
            group.alpha = 0f;
            canvas.enabled = false;
            return;
        }

        Apply(timer);
    }

    private void Apply(float t)
    {
        float stepped = Mathf.Floor(t * StepRate) / StepRate;
        int frame = Mathf.FloorToInt(t * StepRate);

        // Whole-banner fade out.
        float fadeOut = Mathf.Clamp01((t - FadeOutStart) / FadeOutDuration);
        group.alpha = 1f - Quantise(fadeOut, 6f);

        // Full-screen accent flash.
        float flashT = Mathf.Clamp01(stepped / FlashDuration);
        flash.color = new Color(accent.r, accent.g, accent.b, FlashAlpha * (1f - flashT) * (1f - flashT));

        // Letterbox bars slide in and stay until the group fades.
        float barsT = EaseOutCubic(Mathf.Clamp01(stepped / BarsIn));
        float barHeight = LetterboxHeight * barsT;
        topBar.sizeDelta = new Vector2(0f, barHeight);
        bottomBar.sizeDelta = new Vector2(0f, barHeight);

        // Accent lines expand out from the centre, then retract during fade.
        float linesT = EaseOutCubic(Mathf.Clamp01((stepped - LinesStart) / LinesDuration));
        float retract = EaseOutCubic(fadeOut);
        float width = LineWidth * linesT * (1f - 0.6f * retract);
        float jitter = (t < TitleStart + 0.2f && linesT > 0f) ? ((frame % 3) - 1) * 2f : 0f;
        topLine.sizeDelta = new Vector2(width, LineThickness);
        bottomLine.sizeDelta = new Vector2(width, LineThickness);
        float gap = LineGap + 18f * (1f - linesT);
        topLine.anchoredPosition = new Vector2(jitter, gap);
        bottomLine.anchoredPosition = new Vector2(-jitter, -gap);

        // Dark band behind the text so it reads over anything.
        backdrop.rectTransform.sizeDelta = new Vector2(width * 1.05f, gap * 2f);
        backdrop.color = new Color(0f, 0f, 0f, BackdropColor.a * linesT);

        // Small spaced-out label.
        float labelT = Mathf.Clamp01((stepped - LabelStart) / LabelDuration);
        label.alpha = Quantise(labelT, 4f);
        label.characterSpacing = Mathf.Lerp(LabelSpacingStart, LabelSpacingEnd, EaseOutCubic(labelT));

        // Title types / glitches in letter by letter.
        UpdateTitle(t, frame);
    }

    private void UpdateTitle(float t, int frame)
    {
        int length = titleText.Length;
        float typeT = t - TitleStart;
        int revealed = typeT < 0f ? 0 : Mathf.Min(length, Mathf.FloorToInt(typeT / TitleCharInterval) + 1);
        bool typing = revealed < length;

        builder.Length = 0;
        for (int i = 0; i < length; i++)
        {
            char c = titleText[i];
            if (i < revealed || c == ' ')
            {
                // Recently revealed letters occasionally flicker back to a glyph.
                bool fresh = i >= revealed - 2 && typing;
                if (fresh && Hash(frame, i) % 4 == 0)
                    builder.Append(GlitchChar(frame, i));
                else
                    builder.Append(c);
            }
            else if (i < revealed + 3 && typeT >= 0f)
            {
                // Leading glitch glyphs just ahead of the cursor, dimmer.
                builder.Append("<alpha=#66>").Append(GlitchChar(frame, i)).Append("<alpha=#FF>");
            }
            else
            {
                builder.Append("<alpha=#00>").Append(c).Append("<alpha=#FF>");
            }
        }

        title.text = builder.ToString();

        // Stepped flicker of the whole title while typing and just after.
        float settle = TitleStart + length * TitleCharInterval + 0.25f;
        float alpha = 1f;
        Vector2 offset = Vector2.zero;
        if (t < settle)
        {
            int h = Hash(frame, 97);
            alpha = (h % 5 == 0) ? 0.45f : 1f;
            if (h % 7 == 0)
                offset = new Vector2(((h >> 3) % 9) - 4f, 0f);
        }

        title.alpha = typeT < 0f ? 0f : alpha;
        titleRect.anchoredPosition = offset;

        // Accent glow on the outline that cools toward black as it settles.
        float cool = Mathf.Clamp01((t - settle) / 0.4f);
        title.outlineColor = Color.Lerp(new Color(accent.r * 0.6f, accent.g * 0.6f, accent.b * 0.6f, 1f), OutlineColor, cool);
    }

    private void Build()
    {
        TMP_FontAsset font = GameFont.Gameplay;

        whiteSprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0f, 0f, 1f, 1f), new Vector2(0.5f, 0.5f), 1f);

        GameObject canvasObject = new GameObject("BossPhaseBannerCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(CanvasGroup));
        canvasObject.transform.SetParent(transform, false);
        canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = SortingOrder;
        canvas.enabled = false;

        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        group = canvasObject.GetComponent<CanvasGroup>();
        group.alpha = 0f;
        group.interactable = false;
        group.blocksRaycasts = false;

        Transform root = canvasObject.transform;

        flash = CreateImage("Flash", root, Color.clear);
        Stretch(flash.rectTransform);

        topBar = CreateImage("Letterbox Top", root, LetterboxColor).rectTransform;
        topBar.anchorMin = new Vector2(0f, 1f);
        topBar.anchorMax = new Vector2(1f, 1f);
        topBar.pivot = new Vector2(0.5f, 1f);
        topBar.anchoredPosition = Vector2.zero;

        bottomBar = CreateImage("Letterbox Bottom", root, LetterboxColor).rectTransform;
        bottomBar.anchorMin = new Vector2(0f, 0f);
        bottomBar.anchorMax = new Vector2(1f, 0f);
        bottomBar.pivot = new Vector2(0.5f, 0f);
        bottomBar.anchoredPosition = Vector2.zero;

        RectTransform center = CreateRect("Banner", root);
        center.anchorMin = new Vector2(0.5f, 0.5f);
        center.anchorMax = new Vector2(0.5f, 0.5f);
        center.pivot = new Vector2(0.5f, 0.5f);
        center.sizeDelta = new Vector2(LineWidth, LineGap * 2f);
        center.anchoredPosition = new Vector2(0f, 60f);

        backdrop = CreateImage("Backdrop", center, Color.clear);
        CenterRect(backdrop.rectTransform);

        topLineImage = CreateImage("Line Top", center, Color.white);
        topLine = topLineImage.rectTransform;
        CenterRect(topLine);

        bottomLineImage = CreateImage("Line Bottom", center, Color.white);
        bottomLine = bottomLineImage.rectTransform;
        CenterRect(bottomLine);

        label = CreateText("Phase Label", center, font, LabelSize);
        RectTransform labelRect = label.rectTransform;
        CenterRect(labelRect);
        labelRect.sizeDelta = new Vector2(LineWidth, 34f);
        labelRect.anchoredPosition = new Vector2(0f, 44f);
        label.outlineWidth = 0.25f;
        label.outlineColor = OutlineColor;

        title = CreateText("Title", center, font, TitleSize);
        RectTransform titleHolder = CreateRect("Title Holder", center);
        CenterRect(titleHolder);
        titleHolder.sizeDelta = new Vector2(LineWidth * 1.4f, 110f);
        titleHolder.anchoredPosition = new Vector2(0f, -14f);
        title.transform.SetParent(titleHolder, false);
        titleRect = title.rectTransform;
        Stretch(titleRect);
        title.characterSpacing = 14f;
        title.outlineWidth = 0.3f;
        title.outlineColor = OutlineColor;
        title.color = Color.white;
    }

    private TextMeshProUGUI CreateText(string objectName, Transform parent, TMP_FontAsset font, float size)
    {
        GameObject textObject = new GameObject(objectName, typeof(RectTransform), typeof(TextMeshProUGUI));
        textObject.transform.SetParent(parent, false);
        TextMeshProUGUI text = textObject.GetComponent<TextMeshProUGUI>();
        if (font != null)
            text.font = font;
        text.fontSize = size;
        text.fontStyle = font != null ? FontStyles.Normal : FontStyles.Bold;
        text.alignment = TextAlignmentOptions.Center;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.overflowMode = TextOverflowModes.Overflow;
        text.richText = true;
        text.raycastTarget = false;
        return text;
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

    private static void CenterRect(RectTransform rect)
    {
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = Vector2.zero;
    }

    private static float EaseOutCubic(float x)
    {
        float inv = 1f - x;
        return 1f - inv * inv * inv;
    }

    private static float Quantise(float x, float steps)
    {
        return Mathf.Round(x * steps) / steps;
    }

    private static int Hash(int a, int b)
    {
        unchecked
        {
            int h = a * 73856093 ^ b * 19349663;
            h ^= h >> 13;
            h *= 1274126177;
            return h & 0x7fffffff;
        }
    }

    private static char GlitchChar(int frame, int index)
    {
        return GlitchChars[Hash(frame, index + 31) % GlitchChars.Length];
    }
}

using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class PickupCallout : MonoBehaviour
{
    private const float FadeTime = 0.3f;
    private const float FrameThickness = 3f;
    private const float FramePadding = 18f;
    private const float MinimumFrameSize = 90f;
    private const float LeaderStartHeight = 0.55f;
    private const float ElbowHeight = 0.88f;
    private const float LeaderRun = 90f;
    private const float UnderlineThickness = 6f;
    private const float LabelGap = 10f;
    private const float UnderlineExtra = 16f;
    private const float PulseSpeed = 3f;
    private const float PulseAmount = 6f;

    private static readonly Color AccentColor = new Color(0.82f, 0.1f, 0.1f, 1f);
    private static readonly Color ShadowColor = new Color(0f, 0f, 0f, 0.6f);

    private Transform target;
    private Camera viewCamera;
    private RectTransform root;
    private CanvasGroup group;
    private RectTransform[] frameEdges;
    private RectTransform leader;
    private RectTransform underline;
    private TextMeshProUGUI labelText;
    private RectTransform labelShadow;
    private Renderer[] targetRenderers;
    private TMP_FontAsset labelFont;
    private Coroutine fadeRoutine;
    private bool hiding;

    private static readonly Dictionary<Font, TMP_FontAsset> FontAssets = new Dictionary<Font, TMP_FontAsset>();

    public static PickupCallout Create(Transform target, string label, Font font = null)
    {
        var calloutObject = new GameObject("PickupCallout");
        var callout = calloutObject.AddComponent<PickupCallout>();
        callout.target = target;
        callout.targetRenderers = target != null ? target.GetComponentsInChildren<Renderer>() : new Renderer[0];
        callout.labelFont = font != null ? GetFontAsset(font) : GameFont.Gameplay;
        callout.Build(label);
        callout.fadeRoutine = callout.StartCoroutine(callout.Fade(1f));
        return callout;
    }

    public void Hide()
    {
        if (hiding)
            return;

        hiding = true;

        if (fadeRoutine != null)
            StopCoroutine(fadeRoutine);

        fadeRoutine = StartCoroutine(FadeOutAndDestroy());
    }

    private void LateUpdate()
    {
        if (viewCamera == null)
            viewCamera = Camera.main;

        if (target == null || !target.gameObject.activeInHierarchy || viewCamera == null)
        {
            root.gameObject.SetActive(false);
            return;
        }

        if (!TryGetScreenRect(out Vector2 min, out Vector2 max))
        {
            root.gameObject.SetActive(false);
            return;
        }

        root.gameObject.SetActive(true);
        Layout(min, max);
    }

    private bool TryGetScreenRect(out Vector2 min, out Vector2 max)
    {
        min = new Vector2(float.MaxValue, float.MaxValue);
        max = new Vector2(float.MinValue, float.MinValue);

        Bounds bounds = new Bounds(target.position, Vector3.zero);
        bool hasBounds = false;

        foreach (Renderer targetRenderer in targetRenderers)
        {
            if (targetRenderer == null || !targetRenderer.enabled)
                continue;

            if (!hasBounds)
            {
                bounds = targetRenderer.bounds;
                hasBounds = true;
            }
            else
            {
                bounds.Encapsulate(targetRenderer.bounds);
            }
        }

        Vector3 center = bounds.center;
        Vector3 extents = bounds.extents;

        for (int i = 0; i < 8; i++)
        {
            Vector3 corner = center + new Vector3(
                (i & 1) == 0 ? -extents.x : extents.x,
                (i & 2) == 0 ? -extents.y : extents.y,
                (i & 4) == 0 ? -extents.z : extents.z
            );

            Vector3 screenPoint = viewCamera.WorldToScreenPoint(corner);
            if (screenPoint.z <= 0f)
                return false;

            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(root, screenPoint, null, out Vector2 local))
                return false;

            min = Vector2.Min(min, local);
            max = Vector2.Max(max, local);
        }

        float pulse = (Mathf.Sin(Time.unscaledTime * PulseSpeed) * 0.5f + 0.5f) * PulseAmount;
        Vector2 padding = Vector2.one * (FramePadding + pulse);
        min -= padding;
        max += padding;

        Vector2 size = max - min;
        Vector2 middle = (min + max) * 0.5f;
        size.x = Mathf.Max(size.x, MinimumFrameSize);
        size.y = Mathf.Max(size.y, MinimumFrameSize);
        min = middle - size * 0.5f;
        max = middle + size * 0.5f;
        return true;
    }

    private void Layout(Vector2 min, Vector2 max)
    {
        Vector2 size = max - min;

        SetBar(frameEdges[0], new Vector2(min.x, max.y - FrameThickness), new Vector2(size.x, FrameThickness));
        SetBar(frameEdges[1], min, new Vector2(size.x, FrameThickness));
        SetBar(frameEdges[2], min, new Vector2(FrameThickness, size.y));
        SetBar(frameEdges[3], new Vector2(max.x - FrameThickness, min.y), new Vector2(FrameThickness, size.y));

        float underlineWidth = labelText.preferredWidth + UnderlineExtra * 2f;
        bool flip = max.x + LeaderRun + underlineWidth > root.rect.xMax;

        Vector2 start = new Vector2(flip ? min.x : max.x, min.y + size.y * LeaderStartHeight);
        Vector2 elbow = new Vector2(start.x + (flip ? -LeaderRun : LeaderRun), min.y + size.y * ElbowHeight);
        Vector2 delta = elbow - start;

        leader.anchoredPosition = start;
        leader.sizeDelta = new Vector2(delta.magnitude, FrameThickness);
        leader.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);

        float underlineLeft = flip ? elbow.x - underlineWidth + FrameThickness * 0.5f : elbow.x - FrameThickness * 0.5f;
        SetBar(underline, new Vector2(underlineLeft, elbow.y - UnderlineThickness * 0.5f), new Vector2(underlineWidth, UnderlineThickness));

        Vector2 labelPosition = new Vector2(underlineLeft + UnderlineExtra, elbow.y + LabelGap);
        labelText.rectTransform.anchoredPosition = labelPosition;
        labelShadow.anchoredPosition = labelPosition + new Vector2(2f, -2f);
    }

    public static TMP_FontAsset GetFontAsset(Font font)
    {
        if (font == null)
            return null;

        if (!FontAssets.TryGetValue(font, out TMP_FontAsset fontAsset) || fontAsset == null)
        {
            fontAsset = TMP_FontAsset.CreateFontAsset(font);
            FontAssets[font] = fontAsset;
        }

        return fontAsset;
    }

    private static void SetBar(RectTransform bar, Vector2 position, Vector2 size)
    {
        bar.anchoredPosition = position;
        bar.sizeDelta = size;
    }

    private IEnumerator Fade(float targetAlpha)
    {
        float start = group.alpha;

        for (float t = 0f; t < FadeTime; t += Time.unscaledDeltaTime)
        {
            group.alpha = Mathf.Lerp(start, targetAlpha, t / FadeTime);
            yield return null;
        }

        group.alpha = targetAlpha;
        fadeRoutine = null;
    }

    private IEnumerator FadeOutAndDestroy()
    {
        yield return Fade(0f);
        Destroy(gameObject);
    }

    private void Build(string label)
    {
        var canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 90;

        var scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        group = gameObject.AddComponent<CanvasGroup>();
        group.alpha = 0f;
        group.interactable = false;
        group.blocksRaycasts = false;

        var rootObject = new GameObject("Callout", typeof(RectTransform));
        root = (RectTransform)rootObject.transform;
        root.SetParent(transform, false);
        root.anchorMin = Vector2.zero;
        root.anchorMax = Vector2.one;
        root.offsetMin = Vector2.zero;
        root.offsetMax = Vector2.zero;
        root.pivot = new Vector2(0.5f, 0.5f);

        frameEdges = new RectTransform[4];
        for (int i = 0; i < frameEdges.Length; i++)
            frameEdges[i] = CreateBar($"Frame{i}", new Vector2(0f, 0f));

        leader = CreateBar("Leader", new Vector2(0f, 0.5f));
        underline = CreateBar("Underline", new Vector2(0f, 0f));

        labelShadow = CreateLabel("LabelShadow", label, ShadowColor).rectTransform;
        labelText = CreateLabel("Label", label, AccentColor);
    }

    private RectTransform CreateBar(string name, Vector2 pivot)
    {
        var barObject = new GameObject(name, typeof(RectTransform), typeof(Image));
        var bar = (RectTransform)barObject.transform;
        bar.SetParent(root, false);
        bar.anchorMin = new Vector2(0.5f, 0.5f);
        bar.anchorMax = new Vector2(0.5f, 0.5f);
        bar.pivot = pivot;

        var image = barObject.GetComponent<Image>();
        image.color = AccentColor;
        image.raycastTarget = false;
        return bar;
    }

    private TextMeshProUGUI CreateLabel(string name, string label, Color color)
    {
        var textObject = new GameObject(name, typeof(RectTransform));
        var rect = (RectTransform)textObject.transform;
        rect.SetParent(root, false);
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0f, 0f);
        rect.sizeDelta = new Vector2(400f, 44f);

        var text = textObject.AddComponent<TextMeshProUGUI>();
        text.text = label;
        if (labelFont != null)
            text.font = labelFont;

        text.fontSize = 32f;
        text.fontStyle = labelFont != null ? FontStyles.Normal : FontStyles.Bold;
        text.color = color;
        text.alignment = TextAlignmentOptions.BottomLeft;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.raycastTarget = false;
        return text;
    }
}

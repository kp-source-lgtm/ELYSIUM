using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class RunEndCard : MonoBehaviour
{
    private const float FadeTime = 0.6f;
    private const float HoldTime = 4f;
    private const float SkipDelay = 1f;
    private const string CrtMaterialName = "DeathScreenCRT";

    private static readonly Color Accent = new Color(0.45f, 1f, 0.95f, 1f);
    private static readonly int UnscaledTimeId = Shader.PropertyToID("_UnscaledTime");

    private CanvasGroup black;
    private CanvasGroup card;
    private TextMeshProUGUI digits;
    private Material crt;
    private Action finished;

    public static bool Playing { get; private set; }

    public static void Play(float seconds, Action onFinished)
    {
        if (Playing)
            return;

        Playing = true;
        GameObject host = new GameObject("Run End Card");
        RunEndCard endCard = host.AddComponent<RunEndCard>();
        endCard.finished = onFinished;
        endCard.Build(RunTimer.Format(seconds));
        endCard.StartCoroutine(endCard.Run());
    }

    private void OnDestroy()
    {
        Playing = false;
    }

    private void Build(string time)
    {
        Canvas canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 900;
        CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        black = Layer("Black", transform);
        Image backdrop = black.gameObject.AddComponent<Image>();
        backdrop.color = Color.black;
        black.alpha = 0f;

        card = Layer("Card", transform);
        card.alpha = 0f;

        GameObject textObject = new GameObject("Run Time", typeof(RectTransform));
        textObject.transform.SetParent(card.transform, false);
        Stretch((RectTransform)textObject.transform);
        digits = textObject.AddComponent<TextMeshProUGUI>();
        GameFont.Apply(digits);
        digits.text = "<mspace=0.6em>" + time + "</mspace>";
        digits.fontSize = 160f;
        digits.color = Accent;
        digits.alignment = TextAlignmentOptions.Center;
        digits.raycastTarget = false;

        Material glowMaterial = digits.fontMaterial;
        if (glowMaterial.HasProperty(ShaderUtilities.ID_GlowColor))
        {
            glowMaterial.EnableKeyword(ShaderUtilities.Keyword_Glow);
            glowMaterial.SetColor(ShaderUtilities.ID_GlowColor, new Color(0.3f, 1f, 0.9f, 0.5f));
            glowMaterial.SetFloat(ShaderUtilities.ID_GlowOuter, 0.35f);
            glowMaterial.SetFloat(ShaderUtilities.ID_GlowPower, 0.7f);
            digits.UpdateMeshPadding();
        }

        GameObject overlayObject = new GameObject("CRT", typeof(RectTransform), typeof(Image));
        overlayObject.transform.SetParent(card.transform, false);
        Stretch((RectTransform)overlayObject.transform);
        Image overlay = overlayObject.GetComponent<Image>();
        overlay.raycastTarget = false;
        Material source = Resources.Load<Material>(CrtMaterialName);
        if (source != null)
        {
            crt = new Material(source);
            if (crt.HasProperty("_Tint"))
                crt.SetColor("_Tint", Accent);
            overlay.material = crt;
        }
        else
        {
            overlay.enabled = false;
        }
    }

    private static CanvasGroup Layer(string name, Transform parent)
    {
        GameObject layer = new GameObject(name, typeof(RectTransform), typeof(CanvasGroup));
        layer.transform.SetParent(parent, false);
        Stretch((RectTransform)layer.transform);
        return layer.GetComponent<CanvasGroup>();
    }

    private static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    private IEnumerator Run()
    {
        float previousScale = Time.timeScale;
        Time.timeScale = 0f;

        yield return Fade(black, 0f, 1f);
        yield return Fade(card, 0f, 1f);

        float shown = 0f;
        while (shown < HoldTime)
        {
            shown += Time.unscaledDeltaTime;
            if (shown > SkipDelay && SkipPressed())
                break;
            yield return null;
        }

        yield return Fade(card, card.alpha, 0f);

        Time.timeScale = previousScale <= 0f ? 1f : previousScale;
        finished?.Invoke();
    }

    private IEnumerator Fade(CanvasGroup group, float from, float to)
    {
        for (float t = 0f; t < FadeTime; t += Time.unscaledDeltaTime)
        {
            group.alpha = Mathf.Lerp(from, to, t / FadeTime);
            yield return null;
        }

        group.alpha = to;
    }

    private void Update()
    {
        if (crt != null)
            crt.SetFloat(UnscaledTimeId, Time.unscaledTime);

        if (card != null && card.alpha > 0.99f)
            digits.alpha = 0.92f + Mathf.PerlinNoise(Time.unscaledTime * 11f, 0.4f) * 0.08f;
    }

    private static bool SkipPressed()
    {
        if (Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame)
            return true;

        return Mouse.current != null && (Mouse.current.leftButton.wasPressedThisFrame || Mouse.current.rightButton.wasPressedThisFrame);
    }
}

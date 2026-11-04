using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class TutorialPrompt : MonoBehaviour
{
    private const float FadeTime = 0.25f;
    private const float TypeDelay = 0.015f;

    private static readonly Color PanelColor = new Color(0.04f, 0.04f, 0.04f, 0.85f);
    private static readonly Color AccentColor = new Color(0.92f, 0.62f, 0.16f, 1f);
    private static readonly Color CompleteColor = new Color(0.45f, 0.95f, 0.45f, 1f);

    private CanvasGroup group;
    private TextMeshProUGUI headerText;
    private TextMeshProUGUI bodyText;
    private TextMeshProUGUI progressText;
    private TextMeshProUGUI keyText;
    private Coroutine routine;

    public static TutorialPrompt Create()
    {
        var promptObject = new GameObject("TutorialPrompt");
        var prompt = promptObject.AddComponent<TutorialPrompt>();
        prompt.Build();
        return prompt;
    }

    public void Show(string title, string key, string instruction, string progress)
    {
        string keyLabel = string.IsNullOrEmpty(key) ? string.Empty : $"[ {key.ToUpperInvariant()} ]";

        Play(Transition(title.ToUpperInvariant(), keyLabel, instruction, progress));
    }

    public void SetProgress(string progress)
    {
        if (progressText.text != progress)
            progressText.text = progress;
    }

    public void Complete(string label = "COMPLETE")
    {
        if (routine != null)
            StopCoroutine(routine);

        routine = null;
        group.alpha = 1f;
        bodyText.maxVisibleCharacters = int.MaxValue;
        headerText.text = label;
        headerText.color = CompleteColor;
        progressText.text = string.Empty;
        keyText.text = string.Empty;
    }

    public void Hide()
    {
        Play(Fade(0f));
    }

    private void Play(IEnumerator next)
    {
        if (routine != null)
            StopCoroutine(routine);

        routine = StartCoroutine(next);
    }

    private IEnumerator Transition(string header, string keyLabel, string instruction, string progress)
    {
        if (group.alpha > 0f)
            yield return Fade(0f);

        headerText.text = header;
        headerText.color = AccentColor;
        keyText.text = keyLabel;
        bodyText.text = instruction;
        progressText.text = progress;

        bodyText.ForceMeshUpdate();
        int characterCount = bodyText.textInfo.characterCount;
        bodyText.maxVisibleCharacters = 0;

        yield return Fade(1f);

        for (int i = 1; i <= characterCount; i++)
        {
            bodyText.maxVisibleCharacters = i;
            yield return new WaitForSecondsRealtime(TypeDelay);
        }

        routine = null;
    }

    private IEnumerator Fade(float target)
    {
        float start = group.alpha;

        for (float t = 0f; t < FadeTime; t += Time.unscaledDeltaTime)
        {
            group.alpha = Mathf.Lerp(start, target, t / FadeTime);
            yield return null;
        }

        group.alpha = target;
    }

    private void Build()
    {
        var canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;

        var scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        group = gameObject.AddComponent<CanvasGroup>();
        group.alpha = 0f;
        group.interactable = false;
        group.blocksRaycasts = false;

        var panelObject = new GameObject("Panel", typeof(RectTransform), typeof(Image));
        var panel = (RectTransform)panelObject.transform;
        panel.SetParent(transform, false);
        panel.anchorMin = new Vector2(0.5f, 0f);
        panel.anchorMax = new Vector2(0.5f, 0f);
        panel.pivot = new Vector2(0.5f, 0f);
        panel.anchoredPosition = new Vector2(0f, 80f);
        panel.sizeDelta = new Vector2(960f, 170f);
        panelObject.GetComponent<Image>().color = PanelColor;

        var accentBar = new GameObject("Accent", typeof(RectTransform), typeof(Image));
        var accent = (RectTransform)accentBar.transform;
        accent.SetParent(panel, false);
        accent.anchorMin = new Vector2(0f, 0f);
        accent.anchorMax = new Vector2(0f, 1f);
        accent.pivot = new Vector2(0f, 0.5f);
        accent.sizeDelta = new Vector2(6f, 0f);
        accentBar.GetComponent<Image>().color = AccentColor;

        headerText = CreateText("Header", panel, 22f, AccentColor, TextAlignmentOptions.TopLeft);
        Place(headerText.rectTransform, new Vector2(32f, 120f), new Vector2(-160f, -14f));

        bodyText = CreateText("Body", panel, 28f, Color.white, TextAlignmentOptions.TopLeft);
        Place(bodyText.rectTransform, new Vector2(32f, 58f), new Vector2(-160f, -50f));

        progressText = CreateText("Progress", panel, 36f, AccentColor, TextAlignmentOptions.MidlineRight);
        Place(progressText.rectTransform, new Vector2(800f, 58f), new Vector2(-28f, -12f));

        keyText = CreateText("Key", panel, 26f, Color.white, TextAlignmentOptions.Center);
        keyText.textWrappingMode = TextWrappingModes.NoWrap;
        Place(keyText.rectTransform, new Vector2(16f, 12f), new Vector2(-16f, -122f));
    }

    private static TextMeshProUGUI CreateText(string name, Transform parent, float size, Color color, TextAlignmentOptions alignment)
    {
        var textObject = new GameObject(name, typeof(RectTransform));
        textObject.transform.SetParent(parent, false);

        var text = textObject.AddComponent<TextMeshProUGUI>();
        GameFont.Apply(text);
        text.fontSize = size;
        text.color = color;
        text.alignment = alignment;
        text.textWrappingMode = TextWrappingModes.Normal;
        text.richText = true;
        text.raycastTarget = false;
        text.text = string.Empty;
        return text;
    }

    private static void Place(RectTransform rect, Vector2 offsetMin, Vector2 offsetMax)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = offsetMin;
        rect.offsetMax = offsetMax;
    }
}

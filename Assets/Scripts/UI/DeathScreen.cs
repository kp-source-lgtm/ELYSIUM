using System.Collections;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;


public class DeathScreen : MonoBehaviour
{
    private const float PauseBeforeLog = 0.1f;
    private const float RetryButtonDelay = 1f;
    private const float GlitchChance = 0.05f;
    private const float GlitchTime = 0.03f;
    private const int MinCharactersPerFrame = 4;
    private const int MaxCharactersPerFrame = 10;
    private const string GlitchCharacters = "#%&@$?!/\\|01░▒▓¤";

    private const string RebootAttempt = "ATTEMPTING REBOOT";
    private const string RebootDots = "....";
    private const string RebootFailed = " REBOOT FAILED";
    private const float RebootCharacterDelay = 0.04f;
    private const float RebootDotDelay = 0.3f;
    private const float RebootFailedHoldTime = 1.6f;
    private const float PauseBeforeRetype = 0.5f;
    private const float CursorBlinkTime = 0.4f;

    private const string LogResourceName = "DeathScreenText";
    private const string CrtMaterialName = "DeathScreenCRT";

    private const float PowerLineTime = 0.12f;
    private const float PowerOpenTime = 0.2f;
    private const float PowerCollapseTime = 0.16f;
    private const float PowerDotTime = 0.14f;
    private const float PowerDotHoldTime = 0.12f;
    private const float LineThickness = 0.006f;
    private const float TearChance = 0.012f;
    private const float TearOffset = 14f;
    private const float GhostOffset = 2.5f;

    private static readonly Color Phosphor = new Color(0.55f, 1f, 0.62f, 1f);
    private static readonly Color PhosphorGlow = new Color(0.25f, 1f, 0.45f, 0.55f);
    private static readonly Color ScreenColor = new Color(0.01f, 0.035f, 0.02f, 1f);
    private static readonly int UnscaledTimeId = Shader.PropertyToID("_UnscaledTime");

    private static DeathScreen instance;

    private CanvasGroup group;
    private TextMeshProUGUI terminal;
    private TextMeshProUGUI redGhost;
    private TextMeshProUGUI blueGhost;
    private GameObject retryButton;
    private RectTransform screen;
    private Image screenGlow;
    private Material crtMaterial;

    private readonly List<string> lines = new List<string>();
    private string rebootLine = string.Empty;
    private bool rebootShown;
    private bool cursorOn = true;
    private bool restarting;

    public static void Show()
    {
        if (instance != null) return;

        var screenObject = new GameObject("DeathScreen");
        instance = screenObject.AddComponent<DeathScreen>();
        instance.BuildOverlay();

        Time.timeScale = 0f;
        instance.StartCoroutine(instance.Run());
        instance.StartCoroutine(instance.BlinkCursor());
    }

    private void OnDestroy()
    {
        if (instance == this) instance = null;
    }

    private void BuildOverlay()
    {
        var canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 500;

        var scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        gameObject.AddComponent<GraphicRaycaster>();
        EnsureEventSystem();

        group = gameObject.AddComponent<CanvasGroup>();
        group.alpha = 1f;

        var black = new GameObject("Black", typeof(RectTransform), typeof(Image));
        black.transform.SetParent(transform, false);
        StretchToParent((RectTransform)black.transform, Vector2.zero, Vector2.zero);
        black.GetComponent<Image>().color = Color.black;

        var screenObject = new GameObject("Screen", typeof(RectTransform), typeof(Image));
        screenObject.transform.SetParent(transform, false);
        screen = (RectTransform)screenObject.transform;
        StretchToParent(screen, Vector2.zero, Vector2.zero);
        screenGlow = screenObject.GetComponent<Image>();
        screenGlow.color = ScreenColor;
        screenGlow.raycastTarget = false;
        screen.localScale = new Vector3(0f, LineThickness, 1f);

        redGhost = CreateTerminalText(screen, "Ghost Red", new Color(1f, 0.2f, 0.2f, 0.28f), new Vector2(-GhostOffset, 0f));
        blueGhost = CreateTerminalText(screen, "Ghost Blue", new Color(0.2f, 0.5f, 1f, 0.28f), new Vector2(GhostOffset, 0f));
        terminal = CreateTerminalText(screen, "Terminal", Phosphor, Vector2.zero);
        AddPhosphorGlow(terminal);

        var overlayObject = new GameObject("CRT Overlay", typeof(RectTransform), typeof(Image));
        overlayObject.transform.SetParent(transform, false);
        StretchToParent((RectTransform)overlayObject.transform, Vector2.zero, Vector2.zero);
        var overlay = overlayObject.GetComponent<Image>();
        overlay.raycastTarget = false;
        crtMaterial = CreateCrtMaterial();
        if (crtMaterial != null)
            overlay.material = crtMaterial;
        else
            overlay.enabled = false;

        retryButton = CreateButton(transform, "RetryButton", "RETRY", new Vector2(0f, 90f));
        retryButton.SetActive(false);
    }

    private TextMeshProUGUI CreateTerminalText(Transform parent, string name, Color color, Vector2 offset)
    {
        var textObject = new GameObject(name, typeof(RectTransform));
        textObject.transform.SetParent(parent, false);
        StretchToParent((RectTransform)textObject.transform, new Vector2(110f, 180f) + offset, new Vector2(110f, 80f) - offset);
        var text = textObject.AddComponent<TextMeshProUGUI>();
        text.fontSize = 24;
        text.color = color;
        text.alignment = TextAlignmentOptions.TopLeft;
        text.textWrappingMode = TextWrappingModes.Normal;
        text.richText = true;
        text.raycastTarget = false;
        text.text = string.Empty;
        return text;
    }

    private static void AddPhosphorGlow(TextMeshProUGUI text)
    {
        Material material = text.fontMaterial;
        if (!material.HasProperty(ShaderUtilities.ID_GlowColor))
            return;

        material.EnableKeyword(ShaderUtilities.Keyword_Glow);
        material.SetColor(ShaderUtilities.ID_GlowColor, PhosphorGlow);
        material.SetFloat(ShaderUtilities.ID_GlowOuter, 0.4f);
        material.SetFloat(ShaderUtilities.ID_GlowPower, 0.7f);
        text.UpdateMeshPadding();
    }

    private static Material CreateCrtMaterial()
    {
        Material source = Resources.Load<Material>(CrtMaterialName);
        if (source != null)
            return new Material(source);

        Shader shader = Shader.Find("UI/CRTOverlay");
        return shader != null ? new Material(shader) : null;
    }

    private static void EnsureEventSystem()
    {
        if (EventSystem.current != null) return;

        new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
    }

    private IEnumerator Run()
    {
        yield return PowerOn();

        StartCoroutine(ShowRetryButton());

        yield return new WaitForSecondsRealtime(PauseBeforeLog);

        foreach (string line in LoadLog())
            yield return TypeLine(line);

        rebootShown = true;

        while (true)
        {
            yield return TypeReboot(RebootAttempt, RebootCharacterDelay);
            yield return TypeReboot(RebootDots, RebootDotDelay);
            yield return TypeReboot(RebootFailed, RebootCharacterDelay);
            yield return new WaitForSecondsRealtime(RebootFailedHoldTime);

            rebootLine = string.Empty;
            Render();

            yield return new WaitForSecondsRealtime(PauseBeforeRetype);
        }
    }

    private IEnumerator PowerOn()
    {
        Color bright = Color.Lerp(ScreenColor, Phosphor, 0.9f);

        for (float t = 0f; t < PowerLineTime; t += Time.unscaledDeltaTime)
        {
            screen.localScale = new Vector3(Mathf.SmoothStep(0f, 1f, t / PowerLineTime), LineThickness, 1f);
            screenGlow.color = bright;
            yield return null;
        }

        for (float t = 0f; t < PowerOpenTime; t += Time.unscaledDeltaTime)
        {
            float k = Mathf.SmoothStep(0f, 1f, t / PowerOpenTime);
            screen.localScale = new Vector3(1f, Mathf.Lerp(LineThickness, 1f, k), 1f);
            screenGlow.color = Color.Lerp(bright, ScreenColor, k);
            yield return null;
        }

        screen.localScale = Vector3.one;
        screenGlow.color = ScreenColor;
    }

    private IEnumerator PowerOff()
    {
        retryButton.SetActive(false);
        Color bright = Color.Lerp(ScreenColor, Phosphor, 0.9f);

        for (float t = 0f; t < PowerCollapseTime; t += Time.unscaledDeltaTime)
        {
            float k = Mathf.SmoothStep(0f, 1f, t / PowerCollapseTime);
            screen.localScale = new Vector3(1f, Mathf.Lerp(1f, LineThickness, k), 1f);
            screenGlow.color = Color.Lerp(ScreenColor, bright, k);
            yield return null;
        }

        for (float t = 0f; t < PowerDotTime; t += Time.unscaledDeltaTime)
        {
            float k = Mathf.SmoothStep(0f, 1f, t / PowerDotTime);
            screen.localScale = new Vector3(Mathf.Lerp(1f, LineThickness * 0.6f, k), LineThickness, 1f);
            yield return null;
        }

        yield return new WaitForSecondsRealtime(PowerDotHoldTime);
        screen.localScale = Vector3.zero;
    }

    private IEnumerator ShowRetryButton()
    {
        yield return new WaitForSecondsRealtime(RetryButtonDelay);
        retryButton.SetActive(true);
    }

    private IEnumerator TypeReboot(string text, float delay)
    {
        foreach (char character in text)
        {
            rebootLine += character;
            Render();
            yield return new WaitForSecondsRealtime(delay);
        }
    }

    private IEnumerator BlinkCursor()
    {
        while (true)
        {
            yield return new WaitForSecondsRealtime(CursorBlinkTime);
            cursorOn = !cursorOn;
            if (rebootShown) Render();
        }
    }

    private static string[] LoadLog()
    {
        var log = Resources.Load<TextAsset>(LogResourceName);
        if (log == null)
        {
            Debug.LogWarning($"No {LogResourceName}.txt found in a Resources folder, the death screen log will be empty.");
            return new string[0];
        }

        return log.text.Replace("\r", string.Empty).TrimEnd('\n').Split('\n');
    }


    private IEnumerator TypeLine(string line)
    {
        lines.Add(string.Empty);

        int typed = 0;
        while (typed < line.Length)
        {
            if (Random.value < GlitchChance)
            {
                string typedSoFar = lines[lines.Count - 1];
                lines[lines.Count - 1] = typedSoFar + RandomGlitch(Random.Range(1, 4));
                Render();
                yield return new WaitForSecondsRealtime(GlitchTime);
                lines[lines.Count - 1] = typedSoFar;
            }

            int burst = Mathf.Min(Random.Range(MinCharactersPerFrame, MaxCharactersPerFrame + 1), line.Length - typed);
            lines[lines.Count - 1] += line.Substring(typed, burst);
            typed += burst;
            Render();
            yield return null;
        }

        yield return new WaitForSecondsRealtime(Random.Range(0.01f, 0.06f));
    }

    private static string RandomGlitch(int length)
    {
        var glitch = new StringBuilder();
        for (int i = 0; i < length; i++)
            glitch.Append(GlitchCharacters[Random.Range(0, GlitchCharacters.Length)]);
        return glitch.ToString();
    }

    private void Render()
    {
        string text = BuildText();

        Vector2 area = terminal.rectTransform.rect.size;
        while (lines.Count > 1 && terminal.GetPreferredValues(text, area.x, 0f).y > area.y)
        {
            lines.RemoveAt(0);
            text = BuildText();
        }

        terminal.text = text;
        redGhost.text = text;
        blueGhost.text = text;
    }

    private string BuildText()
    {
        var text = new StringBuilder();
        text.Append("<mspace=0.55em>");

        for (int i = 0; i < lines.Count; i++)
        {
            text.Append("<noparse>").Append(lines[i]).Append("</noparse>");
            if (i < lines.Count - 1 || rebootShown) text.Append('\n');
        }

        if (rebootShown)
            text.Append(rebootLine).Append(cursorOn ? "_" : " ");

        return text.ToString();
    }

    private void Update()
    {
        if (crtMaterial != null)
            crtMaterial.SetFloat(UnscaledTimeId, Time.unscaledTime);

        if (screen.localScale.y > 0.99f)
        {
            group.alpha = 0.95f + Mathf.PerlinNoise(Time.unscaledTime * 9f, 0.3f) * 0.05f;
            screen.anchoredPosition = Random.value < TearChance ? new Vector2(Random.Range(-TearOffset, TearOffset), 0f) : Vector2.zero;
        }

        if (!retryButton.activeSelf || restarting)
            return;

        if (Keyboard.current != null &&
            (Keyboard.current.enterKey.wasPressedThisFrame || Keyboard.current.numpadEnterKey.wasPressedThisFrame))
            Restart();
    }

    private void Restart()
    {
        if (restarting) return;

        restarting = true;
        StartCoroutine(RestartAfterPowerOff());
    }

    private IEnumerator RestartAfterPowerOff()
    {
        yield return PowerOff();
        Time.timeScale = 1f;
        GameProgress.Retry();
    }

    private GameObject CreateButton(Transform parent, string name, string label, Vector2 bottomOffset)
    {
        var buttonObject = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
        buttonObject.transform.SetParent(parent, false);
        var rect = (RectTransform)buttonObject.transform;
        rect.anchorMin = new Vector2(0.5f, 0f);
        rect.anchorMax = new Vector2(0.5f, 0f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = bottomOffset;
        rect.sizeDelta = new Vector2(560f, 100f);

        var button = buttonObject.GetComponent<Button>();
        var colors = ColorBlock.defaultColorBlock;
        colors.normalColor = new Color(0.04f, 0.16f, 0.07f, 0.75f);
        colors.highlightedColor = new Color(0.16f, 0.5f, 0.24f, 0.95f);
        colors.pressedColor = new Color(0.3f, 0.8f, 0.4f, 1f);
        colors.selectedColor = colors.highlightedColor;
        colors.fadeDuration = 0.08f;
        button.colors = colors;
        button.onClick.AddListener(Restart);

        var textObject = new GameObject("Text (TMP)", typeof(RectTransform));
        textObject.transform.SetParent(buttonObject.transform, false);
        StretchToParent((RectTransform)textObject.transform, Vector2.zero, Vector2.zero);
        var text = textObject.AddComponent<TextMeshProUGUI>();
        text.text = label;
        text.fontSize = 76;
        text.color = Phosphor;
        text.alignment = TextAlignmentOptions.Center;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.raycastTarget = false;

        return buttonObject;
    }

    private static void StretchToParent(RectTransform rect, Vector2 bottomLeft, Vector2 topRight)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = bottomLeft;
        rect.offsetMax = -topRight;
    }
}

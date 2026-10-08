using System.Collections;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;


public class DeathScreen : MonoBehaviour
{
    private const float FadeTime = 0.4f;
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

    private static DeathScreen instance;

    private CanvasGroup group;
    private TextMeshProUGUI terminal;
    private GameObject retryButton;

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
        group.alpha = 0f;

        var black = new GameObject("Black", typeof(RectTransform), typeof(Image));
        black.transform.SetParent(transform, false);
        StretchToParent((RectTransform)black.transform, Vector2.zero, Vector2.zero);
        black.GetComponent<Image>().color = Color.black;

        var terminalObject = new GameObject("Terminal", typeof(RectTransform));
        terminalObject.transform.SetParent(transform, false);
        StretchToParent((RectTransform)terminalObject.transform, new Vector2(60f, 180f), new Vector2(60f, 50f));
        terminal = terminalObject.AddComponent<TextMeshProUGUI>();
        terminal.fontSize = 24;
        terminal.color = Color.white;
        terminal.alignment = TextAlignmentOptions.TopLeft;
        terminal.textWrappingMode = TextWrappingModes.Normal; 
        terminal.richText = true;
        terminal.raycastTarget = false;
        terminal.text = string.Empty;

        retryButton = CreateButton(transform, "RetryButton", "RETRY", new Vector2(0f, 90f));
        retryButton.SetActive(false);
    }

    private static void EnsureEventSystem()
    {
        if (EventSystem.current != null) return;

        new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
    }

    private IEnumerator Run()
    {
        for (float t = 0f; t < FadeTime; t += Time.unscaledDeltaTime)
        {
            group.alpha = t / FadeTime;
            yield return null;
        }
        group.alpha = 1f;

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
        Time.timeScale = 1f;
        SceneFader.FadeToScene(SceneManager.GetActiveScene().name);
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
        colors.normalColor = new Color(0.15f, 0.15f, 0.15f, 0.6f);
        colors.highlightedColor = new Color(0.5f, 0.5f, 0.5f, 0.9f);
        colors.pressedColor = new Color(0.35f, 0.35f, 0.35f, 1f);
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
        text.color = Color.white;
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

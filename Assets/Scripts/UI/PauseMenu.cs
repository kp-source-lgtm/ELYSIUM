using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class PauseMenu : MonoBehaviour
{
    private const string VolumeKey = "MasterVolume";
    private const string StyleResource = "PauseMenuStyle";
    private const string BlurShaderName = "Hidden/PauseBlur";
    private const float FadeTime = 0.18f;
    private const int BlurDownsample = 4;
    private const int FallbackDownsample = 12;
    private const int BlurIterations = 4;
    private const float KeepPlayingClipLength = 30f;

    private static readonly Color ButtonNormal = new Color(0.15f, 0.15f, 0.15f, 0.6f);
    private static readonly Color ButtonHighlighted = new Color(0.5f, 0.5f, 0.5f, 0.9f);
    private static readonly Color ButtonPressed = new Color(0.35f, 0.35f, 0.35f, 1f);
    private static readonly Color Dim = new Color(0f, 0f, 0f, 0.45f);
    private static readonly Color SubtitleColor = new Color(1f, 1f, 1f, 0.7f);
    private static readonly int BlurDirectionId = Shader.PropertyToID("_BlurDirection");

    private static PauseMenu instance;
    private static bool resetAfterLoad;

    private PauseMenuStyle style;
    private GameObject root;
    private CanvasGroup group;
    private RawImage blurImage;
    private RenderTexture blurTexture;
    private Material blurMaterial;
    private Button resumeButton;
    private Slider volumeSlider;
    private TextMeshProUGUI volumeLabel;
    private Coroutine fade;

    private readonly List<PlayerInput> pausedInputs = new List<PlayerInput>();
    private readonly List<AudioSource> keptSources = new List<AudioSource>();

    private bool paused;
    private bool restarting;
    private float previousTimeScale = 1f;

    public static bool IsPaused => instance != null && instance.paused;

    public static float Volume
    {
        get => Mathf.Clamp01(PlayerPrefs.GetFloat(VolumeKey, 1f));
        set
        {
            float volume = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat(VolumeKey, volume);
            AudioListener.volume = volume;
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        instance = null;
        resetAfterLoad = false;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void ApplySavedVolume()
    {
        AudioListener.volume = Volume;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Install()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        Attach(SceneManager.GetActiveScene());
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (resetAfterLoad)
        {
            resetAfterLoad = false;
            Time.timeScale = 1f;
            AudioListener.pause = false;
        }

        Attach(scene);
    }

    private static void Attach(Scene scene)
    {
        if (instance != null && instance.gameObject.scene == scene)
            return;

        if (FindAnyObjectByType<MainMenu>() != null || FindAnyObjectByType<PlayerController>() == null)
            return;

        GameObject host = new GameObject("PauseMenu");
        SceneManager.MoveGameObjectToScene(host, scene);
        instance = host.AddComponent<PauseMenu>();
    }

    private void OnDestroy()
    {
        if (paused)
        {
            RestoreAudio();
            AudioListener.pause = false;
        }

        ReleaseBlur();

        if (blurMaterial != null)
            Destroy(blurMaterial);

        if (instance == this)
            instance = null;
    }

    private void Update()
    {
        if (restarting || !PausePressed())
            return;

        if (paused)
            Resume();
        else if (CanPause())
            Pause();
    }

    private static bool PausePressed()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard != null && (keyboard.escapeKey.wasPressedThisFrame || keyboard.pKey.wasPressedThisFrame))
            return true;

        Gamepad gamepad = Gamepad.current;
        return gamepad != null && gamepad.startButton.wasPressedThisFrame;
    }

    private static bool CanPause()
    {
        if (Time.timeScale <= 0f)
            return false;

        return FindAnyObjectByType<DeathScreen>() == null && FindAnyObjectByType<SceneFader>() == null;
    }

    private void Pause()
    {
        previousTimeScale = Time.timeScale;

        if (root == null)
            Build();

        CaptureBlur();
        blurImage.texture = blurTexture;

        Time.timeScale = 0f;
        DisablePlayerInput();
        PauseAudio();

        volumeSlider.SetValueWithoutNotify(Volume);
        UpdateVolumeLabel(volumeSlider.value);

        paused = true;
        root.SetActive(true);
        EnsureEventSystem();

        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(Gamepad.current != null ? resumeButton.gameObject : null);

        if (fade != null)
            StopCoroutine(fade);

        fade = StartCoroutine(FadeIn());
    }

    public void Resume()
    {
        if (!paused || restarting)
            return;

        paused = false;

        if (fade != null)
            StopCoroutine(fade);

        fade = null;
        root.SetActive(false);

        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(null);

        Time.timeScale = ResumeTimeScale();
        RestorePlayerInput();
        RestoreAudio();
        AudioListener.pause = false;
        PlayerPrefs.Save();
        blurImage.texture = null;
        ReleaseBlur();
    }

    public void Restart()
    {
        if (!paused || restarting)
            return;

        restarting = true;
        PlayerPrefs.Save();
        resetAfterLoad = true;
        GameProgress.Retry();
    }

    private float ResumeTimeScale()
    {
        if (previousTimeScale >= 1f)
            return previousTimeScale;

        foreach (PlayerHack hack in FindObjectsByType<PlayerHack>(FindObjectsSortMode.None))
        {
            if (hack.IsSelecting)
                return previousTimeScale;
        }

        return 1f;
    }

    private void DisablePlayerInput()
    {
        pausedInputs.Clear();

        foreach (PlayerInput input in FindObjectsByType<PlayerInput>(FindObjectsSortMode.None))
        {
            if (!input.inputIsActive)
                continue;

            input.DeactivateInput();
            pausedInputs.Add(input);
        }
    }

    private void RestorePlayerInput()
    {
        foreach (PlayerInput input in pausedInputs)
        {
            if (input != null)
                input.ActivateInput();
        }

        pausedInputs.Clear();
    }

    private void PauseAudio()
    {
        keptSources.Clear();

        foreach (AudioSource source in FindObjectsByType<AudioSource>(FindObjectsSortMode.None))
        {
            if (source.ignoreListenerPause || !source.isPlaying || !source.loop || source.clip == null)
                continue;

            if (source.clip.length < KeepPlayingClipLength)
                continue;

            source.ignoreListenerPause = true;
            keptSources.Add(source);
        }

        AudioListener.pause = true;
    }

    private void RestoreAudio()
    {
        foreach (AudioSource source in keptSources)
        {
            if (source != null)
                source.ignoreListenerPause = false;
        }

        keptSources.Clear();
    }

    private void CaptureBlur()
    {
        ReleaseBlur();

        int width = Mathf.Max(1, Screen.width);
        int height = Mathf.Max(1, Screen.height);
        RenderTexture full = RenderTexture.GetTemporary(width, height, 24, RenderTextureFormat.Default);

        RenderTexture previousActive = RenderTexture.active;
        RenderTexture.active = full;
        GL.Clear(true, true, Color.black);
        RenderTexture.active = previousActive;

        List<Camera> cameras = new List<Camera>(Camera.allCameras);
        cameras.Sort((a, b) => a.depth.CompareTo(b.depth));

        foreach (Camera view in cameras)
        {
            if (view.targetTexture != null)
                continue;

            view.targetTexture = full;
            view.Render();
            view.targetTexture = null;
        }

        Material material = GetBlurMaterial();
        int downsample = material != null ? BlurDownsample : FallbackDownsample;
        int smallWidth = Mathf.Max(1, width / downsample);
        int smallHeight = Mathf.Max(1, height / downsample);

        blurTexture = new RenderTexture(smallWidth, smallHeight, 0, RenderTextureFormat.Default);
        blurTexture.filterMode = FilterMode.Bilinear;
        blurTexture.wrapMode = TextureWrapMode.Clamp;
        blurTexture.Create();

        RenderTexture half = RenderTexture.GetTemporary(Mathf.Max(1, width / 2), Mathf.Max(1, height / 2), 0, RenderTextureFormat.Default);
        half.filterMode = FilterMode.Bilinear;
        Graphics.Blit(full, half);
        RenderTexture.ReleaseTemporary(full);
        Graphics.Blit(half, blurTexture);
        RenderTexture.ReleaseTemporary(half);

        if (material == null)
            return;

        RenderTexture temp = RenderTexture.GetTemporary(smallWidth, smallHeight, 0, RenderTextureFormat.Default);
        temp.filterMode = FilterMode.Bilinear;
        temp.wrapMode = TextureWrapMode.Clamp;

        for (int i = 0; i < BlurIterations; i++)
        {
            float spread = 1f + i;
            material.SetVector(BlurDirectionId, new Vector4(spread, 0f, 0f, 0f));
            Graphics.Blit(blurTexture, temp, material);
            material.SetVector(BlurDirectionId, new Vector4(0f, spread, 0f, 0f));
            Graphics.Blit(temp, blurTexture, material);
        }

        RenderTexture.ReleaseTemporary(temp);
    }

    private Material GetBlurMaterial()
    {
        if (blurMaterial != null)
            return blurMaterial;

        Shader shader = style != null && style.blurShader != null ? style.blurShader : Shader.Find(BlurShaderName);
        if (shader == null || !shader.isSupported)
            return null;

        blurMaterial = new Material(shader);
        blurMaterial.hideFlags = HideFlags.HideAndDontSave;
        return blurMaterial;
    }

    private void ReleaseBlur()
    {
        if (blurTexture == null)
            return;

        blurTexture.Release();
        Destroy(blurTexture);
        blurTexture = null;
    }

    private IEnumerator FadeIn()
    {
        group.alpha = 0f;

        for (float t = 0f; t < FadeTime; t += Time.unscaledDeltaTime)
        {
            group.alpha = Mathf.SmoothStep(0f, 1f, t / FadeTime);
            yield return null;
        }

        group.alpha = 1f;
        fade = null;
    }

    private void Build()
    {
        style = Resources.Load<PauseMenuStyle>(StyleResource);

        root = new GameObject("Pause Canvas", typeof(RectTransform));
        root.transform.SetParent(transform, false);

        Canvas canvas = root.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 900;

        CanvasScaler scaler = root.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        root.AddComponent<GraphicRaycaster>();
        group = root.AddComponent<CanvasGroup>();

        GameObject blurObject = new GameObject("Blurred Game", typeof(RectTransform), typeof(RawImage));
        blurObject.transform.SetParent(root.transform, false);
        Stretch((RectTransform)blurObject.transform);
        blurImage = blurObject.GetComponent<RawImage>();
        blurImage.color = Color.white;

        GameObject dimObject = new GameObject("Dim", typeof(RectTransform), typeof(Image));
        dimObject.transform.SetParent(root.transform, false);
        Stretch((RectTransform)dimObject.transform);
        Image dim = dimObject.GetComponent<Image>();
        dim.color = Dim;
        dim.raycastTarget = false;

        CreateTitle(root.transform);

        TextMeshProUGUI subtitle = CreateText(root.transform, "Paused", "PAUSED", 48f, new Vector2(0f, 185f), new Vector2(560f, 60f));
        subtitle.color = SubtitleColor;
        subtitle.characterSpacing = 30f;

        resumeButton = CreateButton(root.transform, "ResumeButton", "RESUME", new Vector2(0f, 60f));
        resumeButton.onClick.AddListener(Resume);

        Button restartButton = CreateButton(root.transform, "RestartButton", "RESTART", new Vector2(0f, -60f));
        restartButton.onClick.AddListener(Restart);

        volumeLabel = CreateText(root.transform, "Volume Label", "VOLUME", 52f, new Vector2(0f, -170f), new Vector2(560f, 60f));
        volumeSlider = CreateSlider(root.transform, new Vector2(0f, -230f));
        volumeSlider.onValueChanged.AddListener(OnVolumeChanged);

        root.SetActive(false);
    }

    private void OnVolumeChanged(float value)
    {
        Volume = value;
        UpdateVolumeLabel(value);
    }

    private void UpdateVolumeLabel(float value)
    {
        volumeLabel.text = $"VOLUME  {Mathf.RoundToInt(value * 100f)}%";
    }

    private void CreateTitle(Transform parent)
    {
        if (style == null || style.title == null)
        {
            TextMeshProUGUI fallback = CreateText(parent, "Title", "ELYSIUM", 130f, new Vector2(0f, 300f), new Vector2(900f, 150f));
            fallback.characterSpacing = 12f;
            return;
        }

        GameObject titleObject = new GameObject("Title", typeof(RectTransform), typeof(Image));
        titleObject.transform.SetParent(parent, false);
        RectTransform rect = (RectTransform)titleObject.transform;
        Center(rect, new Vector2(0f, 300f), new Vector2(800f, 130.5f));

        Image title = titleObject.GetComponent<Image>();
        title.sprite = style.title;
        title.preserveAspect = true;
        title.raycastTarget = false;
    }

    private TextMeshProUGUI CreateText(Transform parent, string name, string content, float size, Vector2 position, Vector2 area)
    {
        GameObject textObject = new GameObject(name, typeof(RectTransform));
        textObject.transform.SetParent(parent, false);
        Center((RectTransform)textObject.transform, position, area);

        TextMeshProUGUI text = textObject.AddComponent<TextMeshProUGUI>();
        ApplyFont(text);
        text.text = content;
        text.fontSize = size;
        text.fontStyle = FontStyles.Bold;
        text.characterSpacing = 6f;
        text.color = Color.white;
        text.alignment = TextAlignmentOptions.Center;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.raycastTarget = false;
        return text;
    }

    private Button CreateButton(Transform parent, string name, string label, Vector2 position)
    {
        GameObject buttonObject = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
        buttonObject.transform.SetParent(parent, false);
        Center((RectTransform)buttonObject.transform, position, new Vector2(560f, 100f));

        Image image = buttonObject.GetComponent<Image>();
        image.color = Color.white;

        Button button = buttonObject.GetComponent<Button>();
        button.targetGraphic = image;
        button.colors = MenuColors(ButtonNormal, ButtonHighlighted, ButtonPressed);

        GameObject textObject = new GameObject("Text (TMP)", typeof(RectTransform));
        textObject.transform.SetParent(buttonObject.transform, false);
        Stretch((RectTransform)textObject.transform);

        TextMeshProUGUI text = textObject.AddComponent<TextMeshProUGUI>();
        ApplyFont(text);
        text.text = label;
        text.enableAutoSizing = true;
        text.fontSizeMin = 30f;
        text.fontSizeMax = 90f;
        text.fontStyle = FontStyles.Bold;
        text.characterSpacing = 6f;
        text.color = Color.white;
        text.alignment = TextAlignmentOptions.Center;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.margin = new Vector4(28f, 0f, 28f, 0f);
        text.raycastTarget = false;

        return button;
    }

    private Slider CreateSlider(Transform parent, Vector2 position)
    {
        GameObject sliderObject = new GameObject("Volume Slider", typeof(RectTransform), typeof(Slider));
        sliderObject.transform.SetParent(parent, false);
        Center((RectTransform)sliderObject.transform, position, new Vector2(560f, 24f));

        GameObject backgroundObject = new GameObject("Background", typeof(RectTransform), typeof(Image));
        backgroundObject.transform.SetParent(sliderObject.transform, false);
        Stretch((RectTransform)backgroundObject.transform);
        backgroundObject.GetComponent<Image>().color = ButtonNormal;

        GameObject fillArea = new GameObject("Fill Area", typeof(RectTransform));
        fillArea.transform.SetParent(sliderObject.transform, false);
        Stretch((RectTransform)fillArea.transform);

        GameObject fillObject = new GameObject("Fill", typeof(RectTransform), typeof(Image));
        fillObject.transform.SetParent(fillArea.transform, false);
        RectTransform fillRect = (RectTransform)fillObject.transform;
        Stretch(fillRect);
        Image fill = fillObject.GetComponent<Image>();
        fill.color = new Color(1f, 1f, 1f, 0.85f);
        fill.raycastTarget = false;

        GameObject handleArea = new GameObject("Handle Slide Area", typeof(RectTransform));
        handleArea.transform.SetParent(sliderObject.transform, false);
        RectTransform handleAreaRect = (RectTransform)handleArea.transform;
        Stretch(handleAreaRect);
        handleAreaRect.offsetMin = new Vector2(12f, 0f);
        handleAreaRect.offsetMax = new Vector2(-12f, 0f);

        GameObject handleObject = new GameObject("Handle", typeof(RectTransform), typeof(Image));
        handleObject.transform.SetParent(handleArea.transform, false);
        RectTransform handleRect = (RectTransform)handleObject.transform;
        handleRect.anchorMin = new Vector2(0f, 0f);
        handleRect.anchorMax = new Vector2(0f, 1f);
        handleRect.pivot = new Vector2(0.5f, 0.5f);
        handleRect.sizeDelta = new Vector2(24f, 24f);
        Image handle = handleObject.GetComponent<Image>();
        handle.color = Color.white;

        Slider slider = sliderObject.GetComponent<Slider>();
        slider.fillRect = fillRect;
        slider.handleRect = handleRect;
        slider.targetGraphic = handle;
        slider.direction = Slider.Direction.LeftToRight;
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.wholeNumbers = false;
        slider.colors = MenuColors(Color.white, new Color(0.85f, 0.85f, 0.85f, 1f), new Color(0.7f, 0.7f, 0.7f, 1f));
        slider.SetValueWithoutNotify(Volume);

        return slider;
    }

    private static ColorBlock MenuColors(Color normal, Color highlighted, Color pressed)
    {
        ColorBlock colors = ColorBlock.defaultColorBlock;
        colors.normalColor = normal;
        colors.highlightedColor = highlighted;
        colors.pressedColor = pressed;
        colors.selectedColor = highlighted;
        colors.colorMultiplier = 1f;
        colors.fadeDuration = 0.08f;
        return colors;
    }

    private void ApplyFont(TMP_Text text)
    {
        if (style != null && style.font != null)
            text.font = style.font;
    }

    private static void EnsureEventSystem()
    {
        if (EventSystem.current != null)
            return;

        new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
    }

    private static void Center(RectTransform rect, Vector2 position, Vector2 size)
    {
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
    }

    private static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }
}

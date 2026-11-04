using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class CombatHud : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Health health;

    [Header("Layout")]
    [SerializeField] private float leftMargin = 56f;
    [SerializeField] private float topMargin = 48f;
    [SerializeField, Range(0.1f, 1f / 3f)] private float healthWidthFraction = 1f / 3f;
    [SerializeField] private float secondaryWidth = 420f;
    [SerializeField] private float healthThickness = 10f;
    [SerializeField] private float superThickness = 5f;
    [SerializeField] private float cooldownThickness = 4f;
    [SerializeField] private float rowSpacing = 14f;

    [Header("Colors")]
    [SerializeField] private Color trackColor = new Color(0f, 0f, 0f, 0.4f);
    [SerializeField] private Color textOutlineColor = new Color(0f, 0f, 0f, 0.85f);
    [SerializeField] private Color labelColor = new Color(1f, 1f, 1f, 0.8f);
    [SerializeField] private Color valueColor = new Color(1f, 1f, 1f, 0.92f);
    [SerializeField] private Color healthColor = new Color(0.94f, 0.95f, 0.96f, 1f);
    [SerializeField] private Color lowHealthColor = new Color(0.95f, 0.26f, 0.24f, 1f);
    [SerializeField] private Color trailColor = new Color(0.95f, 0.26f, 0.24f, 0.75f);
    [SerializeField] private Color superChargingColor = new Color(0.98f, 0.66f, 0.2f, 1f);
    [SerializeField] private Color superReadyColor = new Color(1f, 0.86f, 0.32f, 1f);
    [SerializeField] private Color parryColor = new Color(1f, 0.55f, 0.18f, 1f);

    [Header("Visibility")]
    [SerializeField] private float engagedLinger = 4f;
    [SerializeField] private float readyLinger = 0.7f;
    [SerializeField] private float lowHealthThreshold = 0.35f;
    [SerializeField] private float fadeInSpeed = 8f;
    [SerializeField] private float fadeOutSpeed = 2.5f;
    [SerializeField] private float slideDistance = 10f;

    [Header("Hit Feedback")]
    [SerializeField] private float shakeDuration = 0.35f;
    [SerializeField] private float shakeStrength = 7f;
    [SerializeField] private float trailDelay = 0.4f;
    [SerializeField] private float trailSpeed = 0.8f;

    [Header("Super Mode")]
    [SerializeField] private float modeTextSize = 17f;
    [SerializeField] private float modeSwapLinger = 2f;
    [SerializeField] private float modeFlashDuration = 0.45f;

    private class Row
    {
        public RectTransform root;
        public CanvasGroup group;
        public Image fill;
        public Image trail;
        public TextMeshProUGUI label;
        public TextMeshProUGUI value;
        public float height;
        public float alpha;
        public float readyTimer;
        public bool wasCoolingDown;
    }

    private Row healthRow;
    private Row superRow;
    private Row parryRow;
    private Row modeRow;
    private RectTransform column;
    private Canvas canvas;
    private Sprite whiteSprite;
    private TMP_FontAsset hudFont;

    private PlayerController playerController;
    private PlayerParry parry;
    private Supercharge supercharge;

    private float shownHealth = -1f;
    private float trailAmount;
    private float trailDelayTimer;
    private float shakeTimer;
    private float engagedUntil;
    private float superActiveUntil;
    private bool wasInCombat;
    private float modeSwappedAt = -100f;

    public bool ForceModeVisible { get; set; }
    public RectTransform ModeLabel => modeRow != null ? modeRow.label.rectTransform : null;
    public RectTransform Column => column;

    private void Awake()
    {
        if (health == null)
            health = GetComponent<Health>();

        if (health != null)
        {
            playerController = health.GetComponentInParent<PlayerController>();
            parry = health.GetComponentInParent<PlayerParry>();
            supercharge = health.GetComponentInParent<Supercharge>();
        }

        BuildUserInterface();
    }

    private void OnEnable()
    {
        if (health != null)
        {
            health.HealthChanged += HandleHealthChanged;
            HandleHealthChanged(health.CurrentHealth, health.MaximumHealth);
        }

        if (supercharge != null)
        {
            supercharge.ChargeChanged += HandleChargeChanged;
            HandleChargeChanged(supercharge.CurrentCharge, supercharge.MaximumCharge);
            supercharge.ModeChanged += HandleModeChanged;
            RefreshModeText();
        }

        if (playerController != null)
            playerController.Dashed += Engage;

        if (parry != null)
            parry.ParrySucceeded += Engage;
    }

    private void OnDisable()
    {
        if (health != null)
            health.HealthChanged -= HandleHealthChanged;

        if (supercharge != null)
        {
            supercharge.ChargeChanged -= HandleChargeChanged;
            supercharge.ModeChanged -= HandleModeChanged;
        }

        if (playerController != null)
            playerController.Dashed -= Engage;

        if (parry != null)
            parry.ParrySucceeded -= Engage;

        DamageFeedback.SetLowHealth(1f);
    }

    private void Engage()
    {
        engagedUntil = Time.time + engagedLinger;
    }

    private void LateUpdate()
    {
        float deltaTime = Time.unscaledDeltaTime;
        bool inCombat = playerController == null || playerController.InCombat;

        if (inCombat && !wasInCombat)
            Engage();

        wasInCombat = inCombat;

        bool engaged = Time.time < engagedUntil;
        bool lowHealth = shownHealth >= 0f && shownHealth <= lowHealthThreshold;

        UpdateSuperRow(inCombat, engaged, deltaTime);
        UpdateCooldownRow(
            parryRow,
            inCombat && parry != null && parry.ParryUnlocked,
            parry != null ? parry.CooldownRemaining : 0f,
            parry != null ? parry.CooldownDuration : 1f,
            deltaTime);

        bool othersShown = superRow.alpha > 0f || parryRow.alpha > 0f;
        bool healthVisible = inCombat && (engaged || lowHealth || shakeTimer > 0f || othersShown);
        UpdateHealthRow(healthVisible, lowHealth, deltaTime);
        UpdateModeRow(healthVisible, deltaTime);

        LayoutRows();

        bool anyVisible = healthRow.alpha > 0.001f || superRow.alpha > 0.001f || parryRow.alpha > 0.001f
            || modeRow.alpha > 0.001f;

        if (canvas.enabled != anyVisible)
            canvas.enabled = anyVisible;
    }

    private void UpdateHealthRow(bool visible, bool lowHealth, float deltaTime)
    {
        if (trailDelayTimer > 0f)
            trailDelayTimer -= deltaTime;
        else if (trailAmount > healthRow.fill.fillAmount)
            trailAmount = Mathf.Max(healthRow.fill.fillAmount, trailAmount - trailSpeed * deltaTime);

        healthRow.trail.fillAmount = trailAmount;

        if (lowHealth)
        {
            float pulse = 0.55f + 0.45f * Mathf.Sin(Time.unscaledTime * 7f);
            healthRow.fill.color = Color.Lerp(lowHealthColor * 0.7f, lowHealthColor, pulse);
            healthRow.value.color = lowHealthColor;
        }
        else
        {
            healthRow.fill.color = healthColor;
            healthRow.value.color = valueColor;
        }

        shakeTimer = Mathf.Max(shakeTimer - deltaTime, 0f);
        Fade(healthRow, visible, deltaTime);
    }

    private void UpdateSuperRow(bool inCombat, bool engaged, float deltaTime)
    {
        if (supercharge == null)
        {
            Fade(superRow, false, deltaTime);
            return;
        }

        bool ready = supercharge.IsFullyCharged;
        bool charging = Time.time < superActiveUntil;
        bool visible = inCombat && supercharge.SuperchargeUnlocked
            && (charging || ready || supercharge.IsFiring || (engaged && supercharge.NormalizedCharge > 0f));

        if (ready)
        {
            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 5f);
            superRow.fill.color = Color.Lerp(superChargingColor, superReadyColor, pulse);
            superRow.value.color = Color.Lerp(valueColor, superReadyColor, pulse);
        }
        else
        {
            superRow.fill.color = superChargingColor;
            superRow.value.color = valueColor;
        }

        Fade(superRow, visible, deltaTime);
    }

    private void UpdateModeRow(bool healthVisible, float deltaTime)
    {
        bool available = supercharge != null && (supercharge.SuperchargeUnlocked || supercharge.AlwaysAvailable);
        float sinceSwap = Time.unscaledTime - modeSwappedAt;
        bool justSwapped = sinceSwap < modeSwapLinger;

        if (available)
        {
            if (modeRow.label.text != supercharge.ModeName)
                modeRow.label.text = supercharge.ModeName;

            float flash = modeFlashDuration > 0f ? 1f - Mathf.Clamp01(sinceSwap / modeFlashDuration) : 0f;
            modeRow.label.color = Color.Lerp(labelColor, superReadyColor, flash);
            float scale = 1f + 0.18f * flash;
            modeRow.label.rectTransform.localScale = new Vector3(scale, scale, 1f);
        }

        Fade(modeRow, available && (healthVisible || justSwapped || ForceModeVisible), deltaTime);
    }

    private void HandleModeChanged()
    {
        modeSwappedAt = Time.unscaledTime;
        RefreshModeText();
    }

    private void RefreshModeText()
    {
        if (modeRow != null && supercharge != null)
            modeRow.label.text = supercharge.ModeName;
    }

    private void UpdateCooldownRow(Row row, bool available, float remaining, float duration, float deltaTime)
    {
        bool coolingDown = remaining > 0f;

        if (row.wasCoolingDown && !coolingDown)
            row.readyTimer = readyLinger;

        row.wasCoolingDown = coolingDown;
        row.readyTimer = Mathf.Max(0f, row.readyTimer - deltaTime);

        float progress = coolingDown ? 1f - Mathf.Clamp01(remaining / Mathf.Max(duration, 0.01f)) : 1f;
        row.fill.fillAmount = progress;

        Color baseColor = parryColor;

        if (coolingDown)
        {
            row.fill.color = new Color(baseColor.r, baseColor.g, baseColor.b, 0.55f);
            row.value.text = remaining.ToString("0.0");
            row.value.color = valueColor;
        }
        else
        {
            float flash = readyLinger > 0f ? row.readyTimer / readyLinger : 0f;
            row.fill.color = Color.Lerp(baseColor, Color.white, flash);
            row.value.text = "READY";
            row.value.color = Color.Lerp(valueColor, baseColor, 0.6f);
        }

        Fade(row, available && (coolingDown || row.readyTimer > 0f), deltaTime);
    }

    private void Fade(Row row, bool visible, float deltaTime)
    {
        float target = visible ? 1f : 0f;
        float speed = visible ? fadeInSpeed : fadeOutSpeed;
        row.alpha = Mathf.MoveTowards(row.alpha, target, speed * deltaTime);
        row.group.alpha = row.alpha;
    }

    private void LayoutRows()
    {
        Vector2 shake = shakeTimer > 0f
            ? Random.insideUnitCircle * shakeStrength * (shakeTimer / shakeDuration)
            : Vector2.zero;

        float y = 0f;
        y = PlaceRow(healthRow, y, shake);
        y = PlaceRow(modeRow, y, shake);
        y = PlaceRow(superRow, y, Vector2.zero);
        PlaceRow(parryRow, y, Vector2.zero);
    }

    private float PlaceRow(Row row, float y, Vector2 extra)
    {
        float eased = 1f - (1f - row.alpha) * (1f - row.alpha);
        row.root.anchoredPosition = new Vector2(-slideDistance * (1f - eased), y) + extra;
        return y - (row.height + rowSpacing) * eased;
    }

    private void HandleHealthChanged(int currentHealth, int maximumHealth)
    {
        float normalizedHealth = maximumHealth > 0 ? (float)currentHealth / maximumHealth : 0f;

        if (shownHealth >= 0f && normalizedHealth < shownHealth)
        {
            shakeTimer = shakeDuration;
            trailDelayTimer = trailDelay;
            trailAmount = Mathf.Max(trailAmount, shownHealth);
            Engage();
        }
        else
        {
            if (shownHealth >= 0f && normalizedHealth > shownHealth)
                Engage();

            trailAmount = normalizedHealth;
        }

        shownHealth = normalizedHealth;
        DamageFeedback.SetLowHealth(normalizedHealth);

        if (healthRow == null)
            return;

        healthRow.fill.fillAmount = normalizedHealth;
        healthRow.trail.fillAmount = trailAmount;
        healthRow.value.text = currentHealth.ToString();
    }

    private void HandleChargeChanged(float currentCharge, float maximumCharge)
    {
        float normalizedCharge = maximumCharge > 0f ? Mathf.Clamp01(currentCharge / maximumCharge) : 0f;

        if (superRow == null)
            return;

        if (!Mathf.Approximately(superRow.fill.fillAmount, normalizedCharge) && Time.time > 0.1f)
            superActiveUntil = Time.time + engagedLinger * 0.5f;

        superRow.fill.fillAmount = normalizedCharge;
        superRow.value.text = supercharge != null && supercharge.IsFullyCharged
            ? "READY"
            : string.Empty;
    }

    private void BuildUserInterface()
    {
        hudFont = GameFont.Gameplay;

        whiteSprite = Sprite.Create(
            Texture2D.whiteTexture,
            new Rect(0f, 0f, 1f, 1f),
            new Vector2(0.5f, 0.5f),
            1f);

        GameObject canvasObject = new GameObject("CombatHudCanvas", typeof(Canvas), typeof(CanvasScaler));
        canvasObject.transform.SetParent(transform, false);

        canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;

        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        column = CreateRect("Column", canvasObject.transform);
        column.anchorMin = new Vector2(0f, 1f);
        column.anchorMax = new Vector2(healthWidthFraction, 1f);
        column.pivot = new Vector2(0f, 1f);
        column.offsetMin = new Vector2(leftMargin, -topMargin);
        column.offsetMax = new Vector2(0f, -topMargin);

        healthRow = CreateRow("Health", "HP", 0f, healthThickness, true);
        superRow = CreateRow("Super", "SUPER", secondaryWidth, superThickness, false);
        parryRow = CreateRow("Parry", "PARRY", secondaryWidth, cooldownThickness, false);

        superRow.fill.fillAmount = 0f;

        modeRow = CreateTextRow("SuperMode", secondaryWidth, modeTextSize);
    }

    private Row CreateTextRow(string rowName, float width, float size)
    {
        Row row = new Row();

        GameObject rootObject = new GameObject(rowName, typeof(RectTransform), typeof(CanvasGroup));
        rootObject.transform.SetParent(column, false);
        row.root = rootObject.GetComponent<RectTransform>();
        row.height = size + 4f;
        row.root.anchorMin = new Vector2(0f, 1f);
        row.root.anchorMax = new Vector2(0f, 1f);
        row.root.pivot = new Vector2(0f, 1f);
        row.root.sizeDelta = new Vector2(width, row.height);
        row.root.anchoredPosition = Vector2.zero;

        row.group = rootObject.GetComponent<CanvasGroup>();
        row.group.alpha = 0f;
        row.group.interactable = false;
        row.group.blocksRaycasts = false;

        row.label = CreateText("Label", row.root, string.Empty, size, labelColor, TextAlignmentOptions.TopLeft);
        SetTopStrip(row.label.rectTransform, row.height);
        row.label.rectTransform.pivot = new Vector2(0f, 1f);
        row.label.characterSpacing = 8f;
        AddOutline(row.label);

        return row;
    }

    private Row CreateRow(string rowName, string labelText, float width, float thickness, bool withTrail)
    {
        Row row = new Row();

        GameObject rootObject = new GameObject(rowName, typeof(RectTransform), typeof(CanvasGroup));
        rootObject.transform.SetParent(column, false);
        row.root = rootObject.GetComponent<RectTransform>();
        bool stretch = width <= 0f;
        row.height = 28f + thickness;
        row.root.anchorMin = new Vector2(0f, 1f);
        row.root.anchorMax = new Vector2(stretch ? 1f : 0f, 1f);
        row.root.pivot = new Vector2(0f, 1f);
        row.root.sizeDelta = new Vector2(stretch ? 0f : width, row.height);
        row.root.anchoredPosition = Vector2.zero;

        row.group = rootObject.GetComponent<CanvasGroup>();
        row.group.alpha = 0f;
        row.group.interactable = false;
        row.group.blocksRaycasts = false;

        row.label = CreateText("Label", row.root, labelText, 19f, labelColor, TextAlignmentOptions.BottomLeft);
        SetTopStrip(row.label.rectTransform, 22f);
        row.label.characterSpacing = 8f;
        AddOutline(row.label);

        row.value = CreateText("Value", row.root, string.Empty, 19f, valueColor, TextAlignmentOptions.BottomRight);
        SetTopStrip(row.value.rectTransform, 22f);
        row.value.characterSpacing = 2f;
        AddOutline(row.value);

        RectTransform bar = CreateRect("Bar", row.root);
        bar.anchorMin = new Vector2(0f, 0f);
        bar.anchorMax = new Vector2(1f, 0f);
        bar.pivot = new Vector2(0f, 0f);
        bar.sizeDelta = new Vector2(0f, thickness);
        bar.anchoredPosition = Vector2.zero;

        Image track = CreateImage("Track", bar, trackColor);
        Stretch(track.rectTransform);

        if (withTrail)
        {
            row.trail = CreateImage("Trail", bar, trailColor);
            Stretch(row.trail.rectTransform);
            MakeFilled(row.trail);
        }

        row.fill = CreateImage("Fill", bar, Color.white);
        Stretch(row.fill.rectTransform);
        MakeFilled(row.fill);

        return row;
    }

    private void AddOutline(TextMeshProUGUI text)
    {
        text.outlineWidth = 0.28f;
        text.outlineColor = textOutlineColor;

        Material material = text.fontMaterial;
        material.EnableKeyword(ShaderUtilities.Keyword_Underlay);
        material.SetColor(ShaderUtilities.ID_UnderlayColor, new Color(0f, 0f, 0f, 0.6f));
        material.SetFloat(ShaderUtilities.ID_UnderlayOffsetY, -0.6f);
        material.SetFloat(ShaderUtilities.ID_UnderlayDilate, 0.4f);
        material.SetFloat(ShaderUtilities.ID_UnderlaySoftness, 0.6f);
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

    private TextMeshProUGUI CreateText(
        string objectName,
        Transform parent,
        string text,
        float size,
        Color color,
        TextAlignmentOptions alignment)
    {
        GameObject textObject = new GameObject(objectName, typeof(RectTransform), typeof(TextMeshProUGUI));
        textObject.transform.SetParent(parent, false);

        TextMeshProUGUI label = textObject.GetComponent<TextMeshProUGUI>();
        if (hudFont != null)
            label.font = hudFont;

        label.text = text;
        label.fontSize = size;
        label.fontStyle = hudFont != null ? FontStyles.Normal : FontStyles.Bold;
        label.color = color;
        label.alignment = alignment;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.overflowMode = TextOverflowModes.Overflow;
        label.raycastTarget = false;
        return label;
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

    private static void SetTopStrip(RectTransform rect, float height)
    {
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(1f, 1f);
        rect.pivot = new Vector2(0.5f, 1f);
        rect.sizeDelta = new Vector2(0f, height);
        rect.anchoredPosition = Vector2.zero;
    }
}

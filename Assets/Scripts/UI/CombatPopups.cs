using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class CombatPopups : MonoBehaviour
{
    private const float NumberLifetime = 0.8f;
    private const float NumberRise = 70f;
    private const float NumberFontSize = 38f;
    private const string NumberFontPath = "Fonts/Audiowide-Regular";
    private const float BigHitDamage = 100f;
    private const float BarWidth = 84f;
    private const float BarHeight = 9f;
    private const float BarHoldTime = 0.6f;
    private const float BarTrailSpeed = 1.2f;

    private static readonly Color NumberColor = new Color(1f, 0.97f, 0.9f, 1f);
    private static readonly Color BigNumberColor = new Color(1f, 0.72f, 0.2f, 1f);
    private static readonly Color KillNumberColor = new Color(1f, 0.35f, 0.25f, 1f);
    private static readonly Color BarBackgroundColor = new Color(0f, 0f, 0f, 0.7f);
    private static readonly Color BarTrailColor = new Color(1f, 0.95f, 0.85f, 0.95f);
    private static readonly Color BarFillColor = new Color(0.9f, 0.18f, 0.15f, 1f);

    private class DamageNumber
    {
        public TextMeshProUGUI label;
        public Vector3 worldPosition;
        public Vector2 drift;
        public float age;
        public float baseScale;
    }

    private class EnemyBar
    {
        public Health health;
        public float headHeight;
        public RectTransform root;
        public Image trail;
        public Image fill;
        public float trailAmount;
        public float holdTimer;
    }

    private static CombatPopups instance;

    private readonly List<DamageNumber> numbers = new List<DamageNumber>();
    private readonly List<EnemyBar> bars = new List<EnemyBar>();
    private RectTransform canvasRect;
    private Canvas canvas;
    private Sprite whiteSprite;
    private Material outlinedMaterial;
    private TMP_FontAsset numberFont;

    public static void ShowDamage(Health target, int damage, bool killingBlow)
    {
        if (target == null || damage <= 0)
            return;

        if (instance == null)
        {
            GameObject popupObject = new GameObject("CombatPopups");
            instance = popupObject.AddComponent<CombatPopups>();
            instance.Build();
        }

        instance.SpawnNumber(target, damage, killingBlow);
        instance.TrackBar(target);
    }

    private void OnDestroy()
    {
        if (instance == this)
            instance = null;

        if (outlinedMaterial != null)
            Destroy(outlinedMaterial);
    }

    private void Build()
    {
        canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 80;

        CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        canvasRect = (RectTransform)transform;
        whiteSprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0f, 0f, 1f, 1f), new Vector2(0.5f, 0.5f), 1f);

        numberFont = PickupCallout.GetFontAsset(Resources.Load<Font>(NumberFontPath));
        TMP_FontAsset font = numberFont != null ? numberFont : TMP_Settings.defaultFontAsset;

        if (font != null && font.material != null)
        {
            outlinedMaterial = new Material(font.material);
            outlinedMaterial.EnableKeyword(ShaderUtilities.Keyword_Outline);
            outlinedMaterial.SetFloat(ShaderUtilities.ID_OutlineWidth, 0.25f);
            outlinedMaterial.SetColor(ShaderUtilities.ID_OutlineColor, Color.black);
        }
    }

    private void SpawnNumber(Health target, int damage, bool killingBlow)
    {
        GameObject labelObject = new GameObject("DamageNumber", typeof(RectTransform), typeof(TextMeshProUGUI));
        labelObject.transform.SetParent(transform, false);

        TextMeshProUGUI label = labelObject.GetComponent<TextMeshProUGUI>();
        label.text = damage.ToString();
        if (numberFont != null)
            label.font = numberFont;
        label.fontStyle = numberFont != null ? FontStyles.Normal : FontStyles.Bold;
        label.alignment = TextAlignmentOptions.Center;
        label.raycastTarget = false;

        if (outlinedMaterial != null)
            label.fontSharedMaterial = outlinedMaterial;

        bool bigHit = damage >= BigHitDamage;
        label.fontSize = bigHit ? NumberFontSize * 1.4f : NumberFontSize;
        label.color = killingBlow ? KillNumberColor : bigHit ? BigNumberColor : NumberColor;

        RectTransform rect = label.rectTransform;
        rect.sizeDelta = new Vector2(200f, 60f);

        numbers.Add(new DamageNumber
        {
            label = label,
            worldPosition = target.transform.position + Vector3.up * HeadHeight(target),
            drift = new Vector2(Random.Range(-28f, 28f), 0f),
            baseScale = killingBlow || bigHit ? 1.25f : 1f
        });
    }

    private void TrackBar(Health target)
    {
        foreach (EnemyBar existing in bars)
        {
            if (existing.health == target)
            {
                existing.holdTimer = BarHoldTime;
                return;
            }
        }

        RectTransform root = CreateRect("EnemyHealthBar", transform);
        root.sizeDelta = new Vector2(BarWidth, BarHeight);

        Image background = CreateImage("Background", root, BarBackgroundColor);
        Stretch(background.rectTransform, Vector2.zero);

        Image trail = CreateImage("Trail", root, BarTrailColor);
        Stretch(trail.rectTransform, new Vector2(1.5f, 1.5f));
        MakeFilled(trail);

        Image fill = CreateImage("Fill", root, BarFillColor);
        Stretch(fill.rectTransform, new Vector2(1.5f, 1.5f));
        MakeFilled(fill);

        bars.Add(new EnemyBar
        {
            health = target,
            headHeight = HeadHeight(target),
            root = root,
            trail = trail,
            fill = fill,
            trailAmount = 1f,
            holdTimer = BarHoldTime
        });

        fill.fillAmount = target.NormalizedHealth;
    }

    private void LateUpdate()
    {
        Camera view = Camera.main;
        float deltaTime = Time.unscaledDeltaTime;

        for (int i = numbers.Count - 1; i >= 0; i--)
        {
            DamageNumber number = numbers[i];
            number.age += deltaTime;

            if (number.age >= NumberLifetime || number.label == null || view == null)
            {
                if (number.label != null)
                    Destroy(number.label.gameObject);

                numbers.RemoveAt(i);
                continue;
            }

            float progress = number.age / NumberLifetime;
            float pop = number.age < 0.1f ? Mathf.Lerp(1.6f, 1f, number.age / 0.1f) : 1f;
            Vector2 offset = number.drift * progress + Vector2.up * NumberRise * Mathf.Sqrt(progress);

            if (!Place(number.label.rectTransform, view, number.worldPosition, offset))
                continue;

            number.label.rectTransform.localScale = Vector3.one * number.baseScale * pop;
            number.label.alpha = progress < 0.6f ? 1f : 1f - (progress - 0.6f) / 0.4f;
        }

        for (int i = bars.Count - 1; i >= 0; i--)
        {
            EnemyBar bar = bars[i];

            if (bar.health == null || bar.health.IsDead || !bar.health.gameObject.activeInHierarchy || view == null)
            {
                if (bar.root != null)
                    Destroy(bar.root.gameObject);

                bars.RemoveAt(i);
                continue;
            }

            float healthAmount = bar.health.NormalizedHealth;
            bar.fill.fillAmount = healthAmount;

            if (bar.holdTimer > 0f)
                bar.holdTimer -= deltaTime;
            else
                bar.trailAmount = Mathf.Max(healthAmount, bar.trailAmount - BarTrailSpeed * deltaTime);

            bar.trailAmount = Mathf.Max(bar.trailAmount, healthAmount);
            bar.trail.fillAmount = bar.trailAmount;

            Place(bar.root, view, bar.health.transform.position + Vector3.up * bar.headHeight, new Vector2(0f, 14f));
        }
    }

    private bool Place(RectTransform rect, Camera view, Vector3 worldPosition, Vector2 offset)
    {
        Vector3 screenPoint = view.WorldToScreenPoint(worldPosition);
        bool visible = screenPoint.z > 0f;

        if (rect.gameObject.activeSelf != visible)
            rect.gameObject.SetActive(visible);

        if (!visible)
            return false;

        RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screenPoint, null, out Vector2 local);
        rect.anchoredPosition = local + offset;
        return true;
    }

    private static float HeadHeight(Health target)
    {
        bool found = false;
        float top = 0f;

        foreach (Renderer part in target.GetComponentsInChildren<Renderer>())
        {
            if (!(part is MeshRenderer) && !(part is SkinnedMeshRenderer))
                continue;

            top = found ? Mathf.Max(top, part.bounds.max.y) : part.bounds.max.y;
            found = true;
        }

        float height = found ? top - target.transform.position.y : 2f;
        return Mathf.Clamp(height, 1f, 6f) + 0.3f;
    }

    private RectTransform CreateRect(string objectName, Transform parent)
    {
        GameObject rectObject = new GameObject(objectName, typeof(RectTransform));
        rectObject.transform.SetParent(parent, false);
        return (RectTransform)rectObject.transform;
    }

    private Image CreateImage(string objectName, Transform parent, Color color)
    {
        GameObject imageObject = new GameObject(objectName, typeof(RectTransform), typeof(Image));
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

    private static void Stretch(RectTransform rect, Vector2 padding)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = padding;
        rect.offsetMax = -padding;
    }
}

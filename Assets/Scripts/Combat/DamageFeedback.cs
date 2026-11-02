using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class DamageFeedback : MonoBehaviour
{
    private const float Duration = 0.9f;
    private const float ShakeDuration = 0.5f;
    private const float ShakeStrength = 0.3f;
    private const float VignetteAlpha = 0.85f;
    private const float VignetteInnerRadius = 0.25f;
    private const float HitStopDuration = 0.07f;
    private const float HitStopScale = 0.05f;
    private const float LowHealthThreshold = 0.3f;
    private const float LowHealthAlpha = 0.5f;
    private const float LowHealthPulseSpeed = 5f;
    private static readonly Color VignetteColor = new Color(0.85f, 0f, 0f);

    private static DamageFeedback instance;

    private Image vignette;
    private Image lowHealthVignette;
    private Coroutine flash;
    private Coroutine hitStop;
    private float lowHealthAmount;

    public static void Play()
    {
        FlashVignette(VignetteColor, VignetteAlpha, Duration);

        var cameraFollow = FindFirstObjectByType<FixedCameraFollow>();
        if (cameraFollow != null) cameraFollow.Shake(ShakeDuration, ShakeStrength);

        HitStop();
    }

    public static void FlashVignette(Color color, float alpha, float duration)
    {
        DamageFeedback feedback = GetInstance();

        if (feedback.flash != null) feedback.StopCoroutine(feedback.flash);
        feedback.flash = feedback.StartCoroutine(feedback.Flash(color, alpha, duration));
    }

    public static void HitStop()
    {
        if (Time.timeScale < 0.99f)
            return;

        DamageFeedback feedback = GetInstance();

        if (feedback.hitStop == null)
            feedback.hitStop = feedback.StartCoroutine(feedback.HoldHitStop());
    }

    public static void SetLowHealth(float normalizedHealth)
    {
        float amount = normalizedHealth > 0f && normalizedHealth < LowHealthThreshold
            ? 1f - normalizedHealth / LowHealthThreshold
            : 0f;

        if (amount <= 0f && instance == null)
            return;

        GetInstance().lowHealthAmount = amount;
    }

    private static DamageFeedback GetInstance()
    {
        if (instance == null)
        {
            var feedbackObject = new GameObject("DamageFeedback");
            instance = feedbackObject.AddComponent<DamageFeedback>();
            instance.BuildOverlay();
        }

        return instance;
    }

    private IEnumerator HoldHitStop()
    {
        Time.timeScale = HitStopScale;
        yield return new WaitForSecondsRealtime(HitStopDuration);
        ReleaseHitStop();
    }

    private void ReleaseHitStop()
    {
        if (Mathf.Approximately(Time.timeScale, HitStopScale))
            Time.timeScale = 1f;

        hitStop = null;
    }

    private void Update()
    {
        if (lowHealthVignette == null)
            return;

        float alpha = 0f;

        if (lowHealthAmount > 0f)
        {
            float pulse = 0.65f + 0.35f * Mathf.Sin(Time.unscaledTime * LowHealthPulseSpeed);
            alpha = LowHealthAlpha * Mathf.Lerp(0.5f, 1f, lowHealthAmount) * pulse;
        }

        lowHealthVignette.color = new Color(VignetteColor.r, VignetteColor.g, VignetteColor.b, alpha);
    }

    private void OnDisable()
    {
        if (hitStop != null)
        {
            StopCoroutine(hitStop);
            ReleaseHitStop();
        }
    }

    private void OnDestroy()
    {
        if (instance == this) instance = null;
    }

    private void BuildOverlay()
    {
        var canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 90;

        Sprite sprite = CreateVignetteSprite();

        lowHealthVignette = CreateOverlayImage("LowHealthVignette", sprite);
        lowHealthVignette.color = new Color(VignetteColor.r, VignetteColor.g, VignetteColor.b, 0f);

        vignette = CreateOverlayImage("Vignette", sprite);
        SetVignetteColor(VignetteColor, 0f);
    }

    private Image CreateOverlayImage(string objectName, Sprite sprite)
    {
        var imageObject = new GameObject(objectName, typeof(RectTransform), typeof(Image));
        imageObject.transform.SetParent(transform, false);
        var rect = (RectTransform)imageObject.transform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        var image = imageObject.GetComponent<Image>();
        image.sprite = sprite;
        image.raycastTarget = false;
        return image;
    }

    private IEnumerator Flash(Color color, float alpha, float duration)
    {
        for (float t = 0f; t < duration; t += Time.unscaledDeltaTime)
        {
            float progress = t / duration;
            SetVignetteColor(color, alpha * (1f - progress * progress));
            yield return null;
        }

        SetVignetteColor(color, 0f);
        flash = null;
    }

    private void SetVignetteColor(Color color, float alpha)
    {
        vignette.color = new Color(color.r, color.g, color.b, alpha);
    }

    private static Sprite CreateVignetteSprite()
    {
        const int size = 128;
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        texture.wrapMode = TextureWrapMode.Clamp;

        var pixels = new Color[size * size];
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                Vector2 offset = new Vector2(x + 0.5f, y + 0.5f) / size * 2f - Vector2.one;
                float distance = offset.magnitude / Mathf.Sqrt(2f);
                float alpha = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(VignetteInnerRadius, 1f, distance));
                pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
            }
        }

        texture.SetPixels(pixels);
        texture.Apply();
        return Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f));
    }
}

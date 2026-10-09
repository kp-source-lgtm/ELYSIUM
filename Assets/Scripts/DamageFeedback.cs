using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class DamageFeedback : MonoBehaviour
{
    private const float Duration = 0.5f;
    private const float ShakeStrength = 0.15f;
    private const float VignetteAlpha = 0.6f;
    private const float VignetteInnerRadius = 0.6f;
    private static readonly Color VignetteColor = new Color(0.85f, 0f, 0f);

    private static DamageFeedback instance;

    private Image vignette;
    private Coroutine flash;

    public static void Play()
    {
        FlashVignette(VignetteColor, VignetteAlpha, Duration);

        var cameraFollow = FindFirstObjectByType<FixedCameraFollow>();
        if (cameraFollow != null) cameraFollow.Shake(Duration, ShakeStrength);
    }

    public static void FlashVignette(Color color, float alpha, float duration)
    {
        if (instance == null)
        {
            var feedbackObject = new GameObject("DamageFeedback");
            instance = feedbackObject.AddComponent<DamageFeedback>();
            instance.BuildOverlay();
        }

        if (instance.flash != null) instance.StopCoroutine(instance.flash);
        instance.flash = instance.StartCoroutine(instance.Flash(color, alpha, duration));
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

        var vignetteObject = new GameObject("Vignette", typeof(RectTransform), typeof(Image));
        vignetteObject.transform.SetParent(transform, false);
        var rect = (RectTransform)vignetteObject.transform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        vignette = vignetteObject.GetComponent<Image>();
        vignette.sprite = CreateVignetteSprite();
        vignette.raycastTarget = false;
        SetVignetteColor(VignetteColor, 0f);
    }

    private IEnumerator Flash(Color color, float alpha, float duration)
    {
        for (float t = 0f; t < duration; t += Time.deltaTime)
        {
            SetVignetteColor(color, alpha * (1f - t / duration));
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

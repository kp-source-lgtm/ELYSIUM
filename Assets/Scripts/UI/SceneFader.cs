using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Fades the screen (and sound) to black, loads a scene, then fades back in.
// Builds its own overlay at runtime, so nothing needs setting up in the scene.
// Usage: SceneFader.FadeToScene("StartScene");
public class SceneFader : MonoBehaviour
{
    private const float FadeOutTime = 0.8f;
    private const float FadeInTime = 0.6f;

    private static SceneFader instance;

    private CanvasGroup group;

    public static void FadeToScene(string sceneName)
    {
        if (instance != null) return; // already transitioning, ignore extra clicks

        var faderObject = new GameObject("SceneFader");
        DontDestroyOnLoad(faderObject);
        instance = faderObject.AddComponent<SceneFader>();
        instance.BuildOverlay();
        instance.StartCoroutine(instance.Transition(sceneName));
    }

    private void BuildOverlay()
    {
        var canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 1000; // draw on top of everything
        gameObject.AddComponent<GraphicRaycaster>();

        group = gameObject.AddComponent<CanvasGroup>();
        group.alpha = 0f;
        group.blocksRaycasts = true; // stop buttons being clicked mid-fade

        var black = new GameObject("Black", typeof(RectTransform), typeof(Image));
        black.transform.SetParent(transform, false);
        var rect = (RectTransform)black.transform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        black.GetComponent<Image>().color = Color.black;
    }

    private IEnumerator Transition(string sceneName)
    {
        float startVolume = AudioListener.volume;

        // Fade to black and fade the music out together.
        for (float t = 0f; t < FadeOutTime; t += Time.unscaledDeltaTime)
        {
            float k = t / FadeOutTime;
            group.alpha = k;
            AudioListener.volume = startVolume * (1f - k);
            yield return null;
        }
        group.alpha = 1f;

        yield return SceneManager.LoadSceneAsync(sceneName);
        AudioListener.volume = startVolume;

        // Fade back in on the new scene.
        for (float t = 0f; t < FadeInTime; t += Time.unscaledDeltaTime)
        {
            group.alpha = 1f - t / FadeInTime;
            yield return null;
        }

        instance = null;
        Destroy(gameObject);
    }
}

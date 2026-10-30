using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class RunTimer : MonoBehaviour
{
    private static readonly HashSet<string> TimedScenes = new HashSet<string>
    {
        "Battlefield1", "Battlefield2", "Battlefield3", "Underbelly", "Tower", "BossArena",
    };

    private static RunTimer instance;

    public static bool Timing => GameProgress.RunActive && TimedScenes.Contains(SceneManager.GetActiveScene().name);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Create()
    {
        if (instance != null)
            return;

        GameObject host = new GameObject("RunTimer");
        DontDestroyOnLoad(host);
        instance = host.AddComponent<RunTimer>();
    }

    private void OnEnable()
    {
        SceneManager.activeSceneChanged += OnActiveSceneChanged;
    }

    private void OnDisable()
    {
        SceneManager.activeSceneChanged -= OnActiveSceneChanged;
    }

    private void Update()
    {
        if (Timing)
            GameProgress.AddRunTime(Time.deltaTime);
    }

    private void OnActiveSceneChanged(Scene previous, Scene next)
    {
        if (GameProgress.RunActive)
            GameProgress.Save();
    }

    private void OnApplicationPause(bool paused)
    {
        if (paused && GameProgress.RunActive)
            GameProgress.Save();
    }

    private void OnApplicationQuit()
    {
        if (GameProgress.RunActive)
            GameProgress.Save();
    }

    public static string Format(float seconds)
    {
        int hours = Mathf.FloorToInt(seconds / 3600f);
        int minutes = Mathf.FloorToInt((seconds - hours * 3600f) / 60f);
        float remainder = seconds - hours * 3600f - minutes * 60f;
        return hours > 0 ? $"{hours}:{minutes:00}:{remainder:00.00}" : $"{minutes:00}:{remainder:00.00}";
    }
}

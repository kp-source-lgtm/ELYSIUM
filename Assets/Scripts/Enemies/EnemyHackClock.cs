using UnityEngine;

// Keep shader animation and activation timestamps in the same time domain.
// One update for all enemies; scaled game time preserves slow motion and pause.
public sealed class EnemyHackClock : MonoBehaviour
{
    private static readonly int ClockId = Shader.PropertyToID("_LBHackTime");
    private static readonly int ReadyId = Shader.PropertyToID("_LBHackClockReady");

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void CreateClock()
    {
        var clock = new GameObject("Enemy Hack Clock");
        clock.hideFlags = HideFlags.HideInHierarchy;
        DontDestroyOnLoad(clock);
        clock.AddComponent<EnemyHackClock>();
    }

    private void OnEnable()
    {
        Shader.SetGlobalFloat(ClockId, Time.time);
        Shader.SetGlobalFloat(ReadyId, 1f);
    }

    private void LateUpdate()
    {
        Shader.SetGlobalFloat(ClockId, Time.time);
    }

    private void OnDisable()
    {
        // Material previews outside Play mode can still use Unity's built-in clock.
        Shader.SetGlobalFloat(ReadyId, 0f);
    }
}

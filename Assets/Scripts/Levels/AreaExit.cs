using UnityEngine;

[RequireComponent(typeof(Collider))]
public class AreaExit : MonoBehaviour
{
    [SerializeField] private string sceneName;
    [SerializeField] private string spawnId;
    [SerializeField] private bool continueSavedProgress;
    [SerializeField] private string fallbackScene;
    [SerializeField] private bool finishesRun;
    [SerializeField] private bool destroysBgm;

    private bool leaving;

    private void Reset()
    {
        GetComponent<Collider>().isTrigger = true;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (leaving || other.GetComponent<PlayerController>() == null)
            return;

        if (finishesRun)
        {
            if (RunEndCard.Playing)
                return;

            leaving = true;
            GameProgress.FinishRun();
            RunEndCard.Play(GameProgress.LastRunSeconds, Leave);
            return;
        }

        if (destroysBgm)
        {
            GameObject[] bgmList = GameObject.FindGameObjectsWithTag("bgm");
            for (int i = 0; i < bgmList.Length; i++)
            {
                Destroy(bgmList[i]);
            }
        }

        leaving = true;
        Leave();
    }

    private void OnTriggerStay(Collider other)
    {
        OnTriggerEnter(other);
    }

    private void Leave()
    {
        if (!continueSavedProgress)
        {
            if (!string.IsNullOrEmpty(fallbackScene) && !Application.CanStreamedLevelBeLoaded(sceneName))
            {
                GameProgress.SetDestination(sceneName, spawnId);
                CarryPlayerStats();
                GameProgress.Travel(fallbackScene, null, EntryReason.Menu);
                return;
            }

            CarryPlayerStats();
            GameProgress.Travel(sceneName, spawnId, EntryReason.NewArea);
            return;
        }

        if (!GameProgress.Continue())
            GameProgress.Travel(sceneName, spawnId, EntryReason.Menu);
    }

    private void CarryPlayerStats()
    {
        if (!finishesRun)
            GameProgress.CarryPlayerStats(FindAnyObjectByType<PlayerController>());
    }

#if UNITY_EDITOR
    public void EditorSetup(string scene, string spawn, string fallback)
    {
        sceneName = scene;
        spawnId = spawn;
        fallbackScene = fallback;
    }

    public void EditorSetFinishesRun(bool value)
    {
        finishesRun = value;
    }
#endif
}

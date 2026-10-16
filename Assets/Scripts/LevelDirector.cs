using System.Collections;
using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.SceneManagement;

// Runs a level made of stages in order. Remembers the last stage the player reached so that
// retrying after a death resumes there instead of at the start of the level.
public class LevelDirector : MonoBehaviour
{
    private static int checkpoint;
    private static string lastScenePath;

    [SerializeField] private StageDirector[] stages;
    [SerializeField] private GameObject playerSword;
    [SerializeField] private NavMeshSurface navigation;

    [Header("Finish")]
    [SerializeField] private string finishedTitle = "Level 1 cleared";
    [SerializeField] private string finishedDescription = "The signal is coming from somewhere ahead...";
    [SerializeField] private float finishedDuration = 5f;

    private PlayerController player;
    private TutorialPrompt prompt;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetProgress()
    {
        checkpoint = 0;
        lastScenePath = null;
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    // Reloading the same scene is a retry and keeps the checkpoint. Arriving from anywhere else starts over.
    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (mode != LoadSceneMode.Single)
            return;

        if (scene.path != lastScenePath)
            checkpoint = 0;

        lastScenePath = scene.path;
    }

    private void Awake()
    {
        if (navigation != null)
            navigation.BuildNavMesh();
    }

    // Start runs after sceneLoaded, so the checkpoint has already been reset for a fresh arrival.
    private void Start()
    {
        player = FindAnyObjectByType<PlayerController>();
        prompt = TutorialPrompt.Create();

        if (player != null)
            player.InCombat = true;

        if (playerSword != null)
            playerSword.SetActive(true);

        foreach (StageDirector stage in stages)
        {
            stage.Initialize(prompt, player != null ? player.transform : null);
            stage.Started += OnStageStarted;
            stage.Cleared += OnStageCleared;
        }

        if (checkpoint > 0 && checkpoint < stages.Length)
            ResumeAt(checkpoint);
    }

    private void OnDestroy()
    {
        foreach (StageDirector stage in stages)
        {
            if (stage == null)
                continue;

            stage.Started -= OnStageStarted;
            stage.Cleared -= OnStageCleared;
        }
    }

    private void ResumeAt(int stageIndex)
    {
        for (int i = 0; i < stageIndex; i++)
            stages[i].SkipAsCleared();

        if (player != null)
        {
            CharacterController body = player.GetComponent<CharacterController>();
            body.enabled = false;
            player.transform.SetPositionAndRotation(stages[stageIndex].RespawnPoint.position, stages[stageIndex].RespawnPoint.rotation);
            body.enabled = true;
        }

        stages[stageIndex].Begin();
    }

    private void OnStageStarted(StageDirector stage)
    {
        checkpoint = System.Array.IndexOf(stages, stage);
    }

    private void OnStageCleared(StageDirector stage)
    {
        if (stage == stages[stages.Length - 1])
            StartCoroutine(Finish());
    }

    private IEnumerator Finish()
    {
        prompt.Show(finishedTitle, string.Empty, finishedDescription, string.Empty);
        yield return new WaitForSeconds(finishedDuration);
        prompt.Hide();
    }

#if UNITY_EDITOR
    public void EditorSetup(StageDirector[] levelStages, GameObject sword, NavMeshSurface surface)
    {
        stages = levelStages;
        playerSword = sword;
        navigation = surface;
    }
#endif
}

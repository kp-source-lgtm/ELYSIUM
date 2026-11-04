using System.Collections;
using Unity.AI.Navigation;
using UnityEngine;

public class LevelDirector : MonoBehaviour
{
    [SerializeField] private StageDirector[] stages;
    [SerializeField] private GameObject playerSword;
    [SerializeField] private NavMeshSurface navigation;

    [Header("Finish")]
    [SerializeField] private string finishedTitle = "Level 1 cleared";
    [SerializeField] private string finishedDescription = "The signal is coming from somewhere ahead...";
    [SerializeField] private float finishedDuration = 5f;
    [SerializeField] private GameObject finishedExit;
    [SerializeField] private bool showPrompts;

    private PlayerController player;
    private TutorialPrompt prompt;

    public bool IsFinished { get; private set; }

    private void Awake()
    {
        if (navigation != null)
            navigation.BuildNavMesh();

        if (finishedExit != null)
            finishedExit.SetActive(false);
    }

    private void Start()
    {
        player = FindAnyObjectByType<PlayerController>();
        if (showPrompts)
            prompt = TutorialPrompt.Create();

        if (player != null)
        {
            player.InCombat = true;
            GameProgress.ApplyTo(player);
        }

        if (playerSword != null)
            playerSword.SetActive(true);

        foreach (StageDirector stage in stages)
        {
            if (stage == null)
                continue;

            stage.Initialize(prompt, player != null ? player.transform : null);
            stage.Started += OnStageStarted;
            stage.Cleared += OnStageCleared;
        }

        int checkpoint = GameProgress.CheckpointFor(gameObject.scene);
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
        {
            if (stages[i] != null)
                stages[i].SkipAsCleared();
        }

        if (stages[stageIndex] == null)
            return;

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
        GameProgress.SetCheckpoint(System.Array.IndexOf(stages, stage));
    }

    private void OnStageCleared(StageDirector stage)
    {
        if (System.Array.FindLastIndex(stages, s => s != null) == System.Array.IndexOf(stages, stage))
            StartCoroutine(Finish());
    }

    private IEnumerator Finish()
    {
        IsFinished = true;

        if (finishedExit != null)
            finishedExit.SetActive(true);

        if (prompt == null)
            yield break;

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

    public void EditorSetupFinish(string title, string description, GameObject exit)
    {
        finishedTitle = title;
        finishedDescription = description;
        finishedExit = exit;
    }
#endif
}

using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class StageWave
{
    [Tooltip("This wave arrives once the earlier waves are down to this many enemies. 0 waits for all of them.")]
    public int startWhenRemaining;
    public float delay = 1f;
    public EnemySpawn[] spawns;
}

// One stage of a level. Entering its trigger seals the way back, runs its waves, and burns
// the exit open once every enemy is dead.
[RequireComponent(typeof(BoxCollider))]
public class StageDirector : MonoBehaviour
{
    [SerializeField] private string title;
    [TextArea] [SerializeField] private string description;
    [SerializeField] private StageWave[] waves;

    [Header("Objective")]
    [SerializeField] private RelayPylon[] objectives = new RelayPylon[0];
    [SerializeField] private string objectiveTitle = "Disable the relays";
    [SerializeField] private float reinforcementDelay = 4f;

    [Header("Gates")]
    [SerializeField] private StageGate entryGate;
    [SerializeField] private StageGate exitGate;
    [SerializeField] private Transform respawnPoint;

    [Header("Prompt")]
    [SerializeField] private float titleDuration = 4f;
    [SerializeField] private float clearedDuration = 3f;

    private TutorialPrompt prompt;
    private Transform player;

    public bool HasStarted { get; private set; }
    public bool IsCleared { get; private set; }
    public Transform RespawnPoint => respawnPoint != null ? respawnPoint : transform;

    public event Action<StageDirector> Started;
    public event Action<StageDirector> Cleared;

    private void Reset()
    {
        GetComponent<BoxCollider>().isTrigger = true;
    }

    public void Initialize(TutorialPrompt sharedPrompt, Transform playerTransform)
    {
        prompt = sharedPrompt;
        player = playerTransform;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.GetComponent<PlayerController>() != null)
            Begin();
    }

    public void Begin()
    {
        if (HasStarted)
            return;

        HasStarted = true;
        Started?.Invoke(this);
        StartCoroutine(Run());
    }

    // Used when resuming from a later checkpoint: the stage counts as done and its exit is open.
    public void SkipAsCleared()
    {
        HasStarted = true;
        IsCleared = true;

        if (exitGate != null)
            exitGate.OpenImmediately();
    }

    private IEnumerator Run()
    {
        if (entryGate != null)
            entryGate.Seal();

        bool hasObjective = objectives.Length > 0;

        if (prompt != null)
        {
            if (hasObjective)
                prompt.Show(title, string.Empty, description, ObjectiveProgress());
            else
                StartCoroutine(ShowBriefly(() => prompt.Show(title, string.Empty, description, string.Empty), titleDuration));
        }

        List<Health> enemies = new List<Health>();

        for (int i = 0; i < waves.Length; i++)
        {
            StageWave wave = waves[i];

            while (EnemySpawn.CountAlive(enemies) > wave.startWhenRemaining && !ObjectivesDone())
            {
                UpdateObjectivePrompt(hasObjective);
                yield return null;
            }

            if (hasObjective && ObjectivesDone())
                break;

            yield return new WaitForSeconds(wave.delay);

            SpawnWave(wave, enemies);
        }

        if (hasObjective)
        {
            while (!ObjectivesDone())
            {
                UpdateObjectivePrompt(true);

                if (waves.Length > 0 && EnemySpawn.CountAlive(enemies) == 0)
                {
                    yield return new WaitForSeconds(reinforcementDelay);

                    if (!ObjectivesDone())
                        SpawnWave(waves[waves.Length - 1], enemies);
                }

                yield return null;
            }

            DestroyRemaining(enemies);
        }

        while (EnemySpawn.CountAlive(enemies) > 0)
            yield return null;

        IsCleared = true;

        if (prompt != null)
            StartCoroutine(ShowBriefly(() => prompt.Complete("STAGE CLEAR"), clearedDuration));

        if (exitGate != null)
            StartCoroutine(exitGate.Open());

        Cleared?.Invoke(this);
    }

    private void SpawnWave(StageWave wave, List<Health> enemies)
    {
        foreach (EnemySpawn spawn in wave.spawns)
        {
            if (spawn == null)
                continue;

            Health health = spawn.Spawn(player != null ? player.position : transform.position);
            if (health != null)
                enemies.Add(health);
        }
    }

    private bool ObjectivesDone()
    {
        foreach (RelayPylon pylon in objectives)
        {
            if (pylon != null && !pylon.IsDisabled)
                return false;
        }

        return true;
    }

    private string ObjectiveProgress()
    {
        int disabled = 0;
        foreach (RelayPylon pylon in objectives)
        {
            if (pylon == null || pylon.IsDisabled)
                disabled++;
        }

        return $"{objectiveTitle} {disabled}/{objectives.Length}";
    }

    private void UpdateObjectivePrompt(bool hasObjective)
    {
        if (hasObjective && prompt != null)
            prompt.SetProgress(ObjectiveProgress());
    }

    private static void DestroyRemaining(List<Health> enemies)
    {
        foreach (Health enemy in enemies)
        {
            if (enemy == null || enemy.IsDead)
                continue;

            enemy.CanDie = true;
            enemy.TakeDamage(enemy.CurrentHealth);
        }
    }

    private IEnumerator ShowBriefly(Action show, float duration)
    {
        show();
        yield return new WaitForSeconds(duration);
        prompt.Hide();
    }

#if UNITY_EDITOR
    public void EditorSetup(string stageTitle, string stageDescription, StageWave[] stageWaves, StageGate entry, StageGate exit, Transform respawn)
    {
        title = stageTitle;
        description = stageDescription;
        waves = stageWaves;
        entryGate = entry;
        exitGate = exit;
        respawnPoint = respawn;
    }

    public void EditorSetupObjectives(RelayPylon[] pylons, string label)
    {
        objectives = pylons;
        objectiveTitle = label;
    }
#endif
}

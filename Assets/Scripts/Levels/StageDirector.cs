using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

[Serializable]
public class StageWave
{
    [Tooltip("This wave arrives once the earlier waves are down to this many enemies. 0 waits for all of them.")]
    public int startWhenRemaining;
    public float delay = 1f;
    public EnemySpawn[] spawns;
}

public enum SuperEnemyType
{
    Auto,
    None,
    Melee,
    Ranged,
    Controller
}

// One stage of a level. Entering its trigger seals the way back, runs its waves, and burns
// the exit open once every enemy is dead.
[RequireComponent(typeof(BoxCollider))]
public class StageDirector : MonoBehaviour
{
    private class PlannedSpawn
    {
        public EnemySpawn spawn;
        public bool super;

        public PlannedSpawn(EnemySpawn spawn, bool super = false)
        {
            this.spawn = spawn;
            this.super = super;
        }
    }

    [SerializeField] private string title;
    [TextArea] [SerializeField] private string description;
    [SerializeField] private StageWave[] waves;

    [Header("Objective")]
    [SerializeField] private RelayPylon[] objectives = new RelayPylon[0];
    [SerializeField] private string objectiveTitle = "Disable the relays";
    [SerializeField] private float reinforcementDelay = 4f;

    [Header("Pressure")]
    [Tooltip("Waves keep arriving on a timer instead of waiting for the arena to be cleared.")]
    [SerializeField] private bool overlapWaves = true;
    [Tooltip("How far up the tower this stage is (1-4). Higher tiers get more waves, more enemies and faster reinforcements. 0 picks it from the scene name.")]
    [SerializeField] private int tier = 0;
    [Tooltip("Seconds between individual enemies arriving within a wave.")]
    [SerializeField] private float trickleInterval = 0.175f;
    [Tooltip("How far generated reinforcements can be scattered from the authored spawn points.")]
    [SerializeField] private float reinforcementScatter = 2f;
    [Tooltip("Total enemies across every wave, including the hand-placed ones. 0 picks it from the scene (Underbelly 26, Tower 30) or grows with the tier.")]
    [SerializeField] private int totalEnemies = 0;
    [Tooltip("The elite enemy that arrives in the final wave. Auto: Battlefield 2 melee, Underbelly ranged, Tower controller.")]
    [SerializeField] private SuperEnemyType superEnemy = SuperEnemyType.Auto;
    [SerializeField] private float superTelegraphDuration = 1.2f;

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

        if (overlapWaves && !hasObjective && waves.Length > 0)
        {
            yield return RunPressureWaves(enemies);
            yield return FinishStage(enemies);
            yield break;
        }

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

        yield return FinishStage(enemies);
    }

    private IEnumerator FinishStage(List<Health> enemies)
    {
        // Safety net: an enemy that can't reach the player for a while (stuck behind geometry,
        // fell out of the level, never left its spawn parking spot) would stop the stage from
        // ever clearing, so it gets removed.
        Dictionary<Health, float> stuckTime = new Dictionary<Health, float>();
        float nextCheck = 0f;

        while (EnemySpawn.CountAlive(enemies) > 0)
        {
            if (Time.time >= nextCheck)
            {
                nextCheck = Time.time + StuckCheckInterval;
                RemoveStuckEnemies(enemies, stuckTime);
            }

            yield return null;
        }

        IsCleared = true;

        if (prompt != null)
            StartCoroutine(ShowBriefly(() => prompt.Complete("STAGE CLEAR"), clearedDuration));

        if (exitGate != null)
            StartCoroutine(exitGate.Open());

        Cleared?.Invoke(this);
    }

    // ------------------------------------------------------------------ pressure waves
    //
    // Instead of "clear the room, then the next wave appears", enemies trickle in on a timer.
    // Each wave starts a fixed time after the previous one finished arriving, whether or not the
    // player has dealt with it, so slow clearing means fighting several waves at once. Higher tiers
    // (further up the tower) add extra, larger waves, shorten the gap, and allow more enemies alive.

    private int Tier
    {
        get
        {
            if (tier > 0)
                return tier;

            string scene = gameObject.scene.name;
            if (scene.Contains("Tower")) return 4;
            if (scene.Contains("Underbelly")) return 3;
            if (scene.Contains("Battlefield2")) return 2;
            return 1;
        }
    }

    // Tier 1: 3 waves, 4.5s apart, 8 alive max ... Tier 4: 6 waves, 3s apart, 14 alive max.
    private int TotalWaves => waves.Length + Tier;
    private float WaveInterval => Mathf.Max(2f, (10f - Tier) * 0.5f);
    private int MaxAlive => 6 + Tier * 2;

    private int TargetTotal
    {
        get
        {
            if (totalEnemies > 0)
                return totalEnemies;

            string scene = gameObject.scene.name;
            if (scene.Contains("Tower")) return 30;
            if (scene.Contains("Underbelly")) return 26;
            return 0; // grow with the tier instead
        }
    }

    private SuperEnemyType SuperType
    {
        get
        {
            if (superEnemy != SuperEnemyType.Auto)
                return superEnemy;

            string scene = gameObject.scene.name;
            if (scene.Contains("Tower")) return SuperEnemyType.Controller;
            if (scene.Contains("Underbelly")) return SuperEnemyType.Ranged;
            if (scene.Contains("Battlefield2")) return SuperEnemyType.Melee;
            return SuperEnemyType.None;
        }
    }

    private IEnumerator RunPressureWaves(List<Health> enemies)
    {
        List<List<PlannedSpawn>> plan = BuildWavePlan();

        yield return new WaitForSeconds(waves[0].delay);

        for (int i = 0; i < plan.Count; i++)
        {
            yield return TrickleWave(plan[i], enemies);

            if (i == plan.Count - 1)
                break;

            // Next wave arrives on the timer, or almost immediately if the player cleared the field.
            float elapsed = 0f;
            while (elapsed < WaveInterval && EnemySpawn.CountAlive(enemies) > 0)
            {
                elapsed += Time.deltaTime;
                yield return null;
            }

            if (EnemySpawn.CountAlive(enemies) == 0)
                yield return new WaitForSeconds(0.75f);
        }
    }

    private IEnumerator TrickleWave(List<PlannedSpawn> spawns, List<Health> enemies)
    {
        foreach (PlannedSpawn planned in spawns)
        {
            // Hold reinforcements back while the arena is at capacity.
            while (EnemySpawn.CountAlive(enemies) >= MaxAlive)
                yield return null;

            if (planned.super)
                yield return SuperEnemy.Telegraph(planned.spawn.position - Vector3.up * 0.95f, superTelegraphDuration);

            Health health = planned.spawn.Spawn(player != null ? player.position : transform.position);
            if (health != null)
            {
                enemies.Add(health);

                if (planned.super)
                    SuperEnemy.Apply(health.gameObject);
            }

            yield return new WaitForSeconds(trickleInterval);
        }
    }

    // The authored waves are kept as they are; extra waves are generated from the same enemy
    // types and spawn points, each one a little bigger than the last. One enemy in the final wave
    // is swapped for the stage's super enemy.
    private List<List<PlannedSpawn>> BuildWavePlan()
    {
        List<List<PlannedSpawn>> plan = new List<List<PlannedSpawn>>();
        List<EnemySpawn> pool = new List<EnemySpawn>();
        int largestWave = 0;
        int authoredCount = 0;

        foreach (StageWave wave in waves)
        {
            List<PlannedSpawn> authored = new List<PlannedSpawn>();
            if (wave != null && wave.spawns != null)
            {
                foreach (EnemySpawn spawn in wave.spawns)
                {
                    if (spawn == null || spawn.prefab == null)
                        continue;

                    authored.Add(new PlannedSpawn(spawn));
                    if (!spawn.dormant)
                        pool.Add(spawn);
                }
            }

            largestWave = Mathf.Max(largestWave, authored.Count);
            authoredCount += authored.Count;
            plan.Add(authored);
        }

        if (pool.Count == 0)
            return plan;

        foreach (int size in ExtraWaveSizes(authoredCount, largestWave))
        {
            List<PlannedSpawn> generated = new List<PlannedSpawn>();

            for (int i = 0; i < size; i++)
            {
                EnemySpawn source = pool[UnityEngine.Random.Range(0, pool.Count)];
                generated.Add(new PlannedSpawn(new EnemySpawn(source.prefab, ScatterPosition(source.position))));
            }

            plan.Add(generated);
        }

        PlaceSuperEnemy(plan, pool);
        return plan;
    }

    private List<int> ExtraWaveSizes(int authoredCount, int largestWave)
    {
        List<int> sizes = new List<int>();
        int extraWaves = TotalWaves - waves.Length;
        if (extraWaves <= 0)
            return sizes;

        int target = TargetTotal;

        if (target <= 0)
        {
            // No fixed total: each extra wave is bigger than the biggest authored one, and grows.
            for (int extra = 0; extra < extraWaves; extra++)
                sizes.Add(largestWave + 1 + extra + (Tier - 1));

            return sizes;
        }

        // Fixed total: share what's left between the extra waves, back-loaded so they build up.
        int remaining = Mathf.Max(0, target - authoredCount);
        int baseSize = remaining / extraWaves;
        int leftover = remaining % extraWaves;

        for (int extra = 0; extra < extraWaves; extra++)
            sizes.Add(baseSize + (extra >= extraWaves - leftover ? 1 : 0));

        if (extraWaves >= 4 && sizes[0] > 1)
        {
            sizes[0]--;
            sizes[sizes.Count - 1]++;
        }

        return sizes;
    }

    private void PlaceSuperEnemy(List<List<PlannedSpawn>> plan, List<EnemySpawn> pool)
    {
        SuperEnemyType type = SuperType;
        if (type == SuperEnemyType.None || plan.Count == 0)
            return;

        EnemySpawn source = null;
        foreach (EnemySpawn candidate in pool)
        {
            if (IsType(candidate.prefab, type))
            {
                source = candidate;
                break;
            }
        }

        if (source == null)
            return;

        // Replaces the last enemy of the final wave, so the stage total stays the same.
        List<PlannedSpawn> finalWave = plan[plan.Count - 1];
        PlannedSpawn super = new PlannedSpawn(new EnemySpawn(source.prefab, source.position), true);

        if (finalWave.Count > 0)
            finalWave[finalWave.Count - 1] = super;
        else
            finalWave.Add(super);
    }

    private static bool IsType(GameObject prefab, SuperEnemyType type)
    {
        if (prefab == null)
            return false;

        switch (type)
        {
            case SuperEnemyType.Melee: return prefab.GetComponentInChildren<MeleeEnemy>(true) != null;
            case SuperEnemyType.Ranged: return prefab.GetComponentInChildren<RangedEnemy>(true) != null;
            case SuperEnemyType.Controller: return prefab.GetComponentInChildren<ControllerEnemy>(true) != null;
            default: return false;
        }
    }

    // Only accepts a scattered point that is walkable and connected to the authored spawn point,
    // so reinforcements can't land on a separate patch of navmesh behind a wall or on another floor.
    private Vector3 ScatterPosition(Vector3 position)
    {
        if (!NavMesh.SamplePosition(position, out NavMeshHit origin, 2f, NavMesh.AllAreas))
            return position;

        NavMeshPath path = new NavMeshPath();

        for (int attempt = 0; attempt < 4; attempt++)
        {
            Vector2 offset = UnityEngine.Random.insideUnitCircle * reinforcementScatter;
            Vector3 candidate = position + new Vector3(offset.x, 0f, offset.y);

            if (!NavMesh.SamplePosition(candidate, out NavMeshHit hit, reinforcementScatter, NavMesh.AllAreas))
                continue;

            if (Mathf.Abs(hit.position.y - origin.position.y) > 0.75f)
                continue;

            if (!NavMesh.CalculatePath(origin.position, hit.position, NavMesh.AllAreas, path) || path.status != NavMeshPathStatus.PathComplete)
                continue;

            return new Vector3(hit.position.x, position.y, hit.position.z); // keep the authored spawn height
        }

        return position;
    }

    private const float StuckCheckInterval = 0.5f;
    private const float StuckRemoveAfter = 6f;

    private void RemoveStuckEnemies(List<Health> enemies, Dictionary<Health, float> stuckTime)
    {
        bool hasPlayerPoint = false;
        Vector3 playerPoint = Vector3.zero;
        if (player != null && NavMesh.SamplePosition(player.position, out NavMeshHit playerHit, 2f, NavMesh.AllAreas))
        {
            hasPlayerPoint = true;
            playerPoint = playerHit.position;
        }

        NavMeshPath path = new NavMeshPath();

        foreach (Health enemy in enemies)
        {
            if (enemy == null || enemy.IsDead)
                continue;

            bool stuck = IsStuck(enemy, hasPlayerPoint, playerPoint, path);
            float time = stuck && stuckTime.TryGetValue(enemy, out float previous) ? previous + StuckCheckInterval : 0f;
            stuckTime[enemy] = time;

            if (time < StuckRemoveAfter)
                continue;

            Debug.LogWarning($"[StageDirector] Removing unreachable enemy '{enemy.name}' at {enemy.transform.position} so '{title}' can clear.", enemy);
            Destroy(enemy.gameObject);
        }
    }

    private static bool IsStuck(Health enemy, bool hasPlayerPoint, Vector3 playerPoint, NavMeshPath path)
    {
        Vector3 position = enemy.transform.position;

        // Fell out of the level, or still parked at EnemyBase's off-screen spawn spot.
        if (position.y < -20f)
            return true;

        NavMeshAgent agent = enemy.GetComponent<NavMeshAgent>();
        if (agent == null || !agent.enabled)
            return false; // still in its spawn-in, or not a walking enemy

        if (!agent.isOnNavMesh)
            return true;

        if (!hasPlayerPoint)
            return false; // player is somewhere odd (mid-dash over a gap); don't punish the enemy

        return !NavMesh.CalculatePath(position, playerPoint, NavMesh.AllAreas, path) || path.status != NavMeshPathStatus.PathComplete;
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

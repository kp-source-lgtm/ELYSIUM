using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public class Area3Encounter : MonoBehaviour
{
    private const int SwordNotTaken = GameProgress.NoCheckpoint;

    [Header("Sword Pickup")]
    [SerializeField] private GameObject pedestalSword;
    [SerializeField] private GameObject playerSword;
    [SerializeField] private GameObject[] objectiveMarkers;
    [SerializeField] private float pickupRadius = 2.5f;
    [SerializeField] private string swordCallout = "Pick Up Sword";
    [SerializeField] private string swordCalloutFont = "Fonts/Audiowide-Regular";

    [Header("Tutorial")]
    [SerializeField] private TutorialStep[] steps;
    [SerializeField] private float delayBetweenSteps = 1.5f;
    [SerializeField] private float finishedPromptDuration = 2.5f;
    [SerializeField] private float carriedStepDelay = 0.4f;

    [Header("Super Swap Hint")]
    [SerializeField] private string swapHintTop = "PRESS E";
    [SerializeField] private string swapHintBottom = "TO SWAP BETWEEN SUPERS";
    [SerializeField] private float swapHintDuration = 10f;

    [Header("Slow Motion")]
    [SerializeField] private float slowMotionScale = 0.15f;
    [SerializeField] private float slowMotionBlend = 0.2f;
    [SerializeField] private float parryShotDelay = 0.1f;
    [SerializeField] private float dodgeShotDelay = 0.05f;
    [SerializeField] private float parryFallbackTime = 0.6f;

    [Header("Next Scene")]
    [SerializeField] private string nextScene = "Assets/Scenes/Level1Tutorial/Battlefield.unity";
    [SerializeField] private string nextSpawnId = "FromArea3";
    [SerializeField] private string menuScene = "Assets/Scenes/Level1Tutorial/SceneElevator.unity";
    [SerializeField] private GameObject exitTrigger;

    [Header("Opening")]
    [SerializeField] private Transform[] treesToBurn;
    [SerializeField] private GameObject[] wallsToRemove;
    [SerializeField] private float burnDuration = 2.5f;
    [SerializeField] private float burnStagger = 0.25f;
    [SerializeField] private Color emberColor = new Color(1f, 0.35f, 0.08f);
    [SerializeField] private Color charredColor = new Color(0.06f, 0.05f, 0.05f);

    [Header("Navigation")]
    [SerializeField] private Vector3 navMeshCenter = new Vector3(-1.5f, 0f, 10f);
    [SerializeField] private Vector2 navMeshSize = new Vector2(64f, 59f);

    [Header("BGM")]
    [SerializeField] private AudioSource bgm;

    private PlayerController player;
    private PlayerCombat combat;
    private PlayerParry parry;
    private PlayerHack hack;
    private Supercharge supercharge;
    private PickupCallout swordCalloutUI;
    private NavMeshDataInstance navMeshInstance;

    private bool swordTaken;
    private TutorialGoal activeGoal;
    private int goalProgress;

    private List<Health> carriedEnemies = new List<Health>();
    private PickupCallout beatCallout;
    private readonly List<RangedEnemy> heldShooters = new List<RangedEnemy>();
    private bool wakeShooters;
    private bool beatActive;
    private bool beatFinished;
    private bool shotPending;
    private bool slowApplied;
    private float slowCurrent = 1f;
    private float baseFixedDeltaTime;

    private void Awake()
    {
        baseFixedDeltaTime = Time.fixedDeltaTime;
        BuildNavMesh();

        if (exitTrigger != null)
            exitTrigger.SetActive(false);

        foreach (TutorialStep step in steps)
        {
            if (step.group != null)
                step.group.SetActive(false);
        }

        if (bgm == null)
        {
            bgm = GetComponent<AudioSource>();
        }
    }

    private void Start()
    {
        player = FindAnyObjectByType<PlayerController>();

        if (player == null)
            return;

        combat = player.GetComponent<PlayerCombat>();
        parry = player.GetComponent<PlayerParry>();
        hack = player.GetComponent<PlayerHack>();
        supercharge = player.GetComponent<Supercharge>();

        player.Dashed += OnDashed;
        if (combat != null) combat.Attacked += OnAttacked;
        if (parry != null) parry.ParrySucceeded += OnParrySucceeded;
        if (parry != null) parry.ParryStarted += OnParryStarted;
        if (hack != null) hack.EnemyHacked += OnEnemyHacked;
        if (supercharge != null) supercharge.Fired += OnSuperchargeFired;

        SetUnlocked(PlayerAbility.None);

        int checkpoint = GameProgress.CheckpointFor(gameObject.scene);
        if (checkpoint == SwordNotTaken)
        {
            if (pedestalSword != null && !string.IsNullOrEmpty(swordCallout))
                swordCalloutUI = PickupCallout.Create(pedestalSword.transform, swordCallout, Resources.Load<Font>(swordCalloutFont));

            return;
        }

        EquipSword();
        StartCoroutine(RunTutorial(checkpoint));
    }

    private void OnDestroy()
    {
        navMeshInstance.Remove();
        RestoreTime();

        if (beatCallout != null)
            Destroy(beatCallout.gameObject);

        if (player == null)
            return;

        player.Dashed -= OnDashed;
        if (combat != null) combat.Attacked -= OnAttacked;
        if (parry != null) parry.ParrySucceeded -= OnParrySucceeded;
        if (parry != null) parry.ParryStarted -= OnParryStarted;
        if (hack != null) hack.EnemyHacked -= OnEnemyHacked;
        if (supercharge != null) supercharge.Fired -= OnSuperchargeFired;
    }

    private void Update()
    {
        UpdateSlowMotion();

        if (swordTaken || player == null || pedestalSword == null)
            return;

        Vector3 offset = player.transform.position - pedestalSword.transform.position;
        offset.y = 0f;

        if (offset.sqrMagnitude <= pickupRadius * pickupRadius)
        {
            EquipSword();
            StartCoroutine(RunTutorial(0));
        }
    }

    private void EquipSword()
    {
        swordTaken = true;

        if (swordCalloutUI != null)
        {
            swordCalloutUI.Hide();
            swordCalloutUI = null;
        }

        if (pedestalSword != null)
            pedestalSword.SetActive(false);

        if (playerSword != null)
            playerSword.SetActive(true);

        foreach (GameObject marker in objectiveMarkers)
        {
            if (marker != null)
                marker.SetActive(false);
        }

        AudioSource music = MusicControl.Playing != null ? MusicControl.Playing : bgm;
        if (music != null && !music.isPlaying)
            music.Play();

        player.InCombat = true;
    }

    private IEnumerator RunTutorial(int firstStep)
    {
        for (int i = firstStep; i < steps.Length; i++)
        {
            if (i == 0 || !steps[i - 1].keepEnemiesForNextStep)
                GameProgress.SetCheckpoint(i);

            yield return RunStep(i);

            if (i < steps.Length - 1)
                yield return new WaitForSeconds(steps[i].keepEnemiesForNextStep ? carriedStepDelay : delayBetweenSteps);
        }

        GameProgress.SetCheckpoint(steps.Length);
        SetUnlocked(UnlockedThrough(steps.Length - 1));

        GameProgress.CompleteTutorial(UnlockedThrough(steps.Length - 1), nextScene, nextSpawnId);

        OpenExit();
        StartCoroutine(ShowSwapHint());

        yield return new WaitForSeconds(finishedPromptDuration);
        if (exitTrigger != null)
            yield break;

        if (!GameProgress.Continue() && !string.IsNullOrEmpty(menuScene))
            GameProgress.Travel(menuScene, null, EntryReason.Menu);
    }

    private IEnumerator RunStep(int index)
    {
        TutorialStep step = steps[index];

        SetUnlocked(UnlockedThrough(index));
        player.MovementUnlocked = !step.rootPlayer;

        if (step.fillSupercharge && supercharge != null)
            supercharge.AddCharge(supercharge.MaximumCharge);

        activeGoal = step.goal;
        goalProgress = 0;
        beatActive = false;
        beatFinished = !step.slowMotion;
        shotPending = false;

        List<Health> enemies = ActivateEnemies(step);
        bool protecting = step.protectEnemiesUntilGoal && step.goal != TutorialGoal.None;
        SetCanDie(enemies, !protecting);

        Health beatTarget = CalloutTarget(enemies, step.calloutIndex);
        heldShooters.Clear();
        wakeShooters = step.wakeAfterShot;

        if (step.holdFireUntilParry || step.holdFireUntilDodge)
        {
            foreach (Health enemy in enemies)
            {
                RangedEnemy shooter = enemy != null ? enemy.GetComponent<RangedEnemy>() : null;
                if (shooter == null)
                    continue;

                shooter.ShowReady(player.transform);
                heldShooters.Add(shooter);
            }
        }

        float beatTimer = 0f;

        while (!IsComplete(step, enemies))
        {
            if (!beatFinished && !beatActive)
            {
                beatTimer += Time.deltaTime;

                if (BeatReady(step, beatTarget, beatTimer))
                    StartBeat(step, beatTarget);
            }

            if (protecting && goalProgress >= step.goalCount && !step.keepEnemiesForNextStep)
            {
                protecting = false;
                SetCanDie(enemies, true);
            }

            yield return null;
        }

        EndBeat();

        carriedEnemies.Clear();

        if (step.keepEnemiesForNextStep)
        {
            foreach (Health enemy in enemies)
            {
                if (enemy != null && !enemy.IsDead)
                    carriedEnemies.Add(enemy);
            }
        }
        else if (step.endWhenGoalMet)
        {
            SetCanDie(enemies, true);

            if (step.finishDelay > 0f)
                yield return new WaitForSeconds(step.finishDelay);

            DestroyRemaining(enemies);
        }

        player.MovementUnlocked = true;

        activeGoal = TutorialGoal.None;
        heldShooters.Clear();
    }

    private static Health CalloutTarget(List<Health> enemies, int index)
    {
        if (index >= 0 && index < enemies.Count && enemies[index] != null && !enemies[index].IsDead)
            return enemies[index];

        foreach (Health enemy in enemies)
        {
            if (enemy != null && !enemy.IsDead)
                return enemy;
        }

        return null;
    }

    private bool BeatReady(TutorialStep step, Health target, float elapsed)
    {
        if (elapsed < step.slowMotionDelay)
            return false;

        if (target == null || target.IsDead || !target.gameObject.activeInHierarchy)
            return target == null;

        if (step.slowMotionRange <= 0f)
            return true;

        Vector3 offset = target.transform.position - player.transform.position;
        offset.y = 0f;
        return offset.sqrMagnitude <= step.slowMotionRange * step.slowMotionRange;
    }

    private void StartBeat(TutorialStep step, Health target)
    {
        beatActive = true;

        if (target != null && !string.IsNullOrEmpty(step.calloutTop))
            beatCallout = PickupCallout.Create(target.transform, step.calloutTop, step.calloutBottom, Resources.Load<Font>(swordCalloutFont));
    }

    private void EndBeat()
    {
        beatActive = false;
        beatFinished = true;

        if (slowApplied && Time.timeScale > 0f)
            slowCurrent = Mathf.Max(slowCurrent, Time.timeScale);

        if (beatCallout != null)
        {
            beatCallout.Hide();
            beatCallout = null;
        }
    }

    private void ReleaseBeat(TutorialGoal goal)
    {
        if (activeGoal == goal && beatActive)
            EndBeat();
    }

    private void UpdateSlowMotion()
    {
        if (!beatActive && !slowApplied)
            return;

        float target = beatActive ? slowMotionScale : 1f;
        float speed = (1f - slowMotionScale) / Mathf.Max(0.01f, slowMotionBlend);
        slowCurrent = Mathf.MoveTowards(slowCurrent, target, speed * Time.unscaledDeltaTime);

        if (PauseMenu.IsPaused || Time.timeScale <= 0f || (hack != null && hack.IsSelecting))
            return;

        Time.timeScale = slowCurrent;
        Time.fixedDeltaTime = baseFixedDeltaTime * slowCurrent;
        slowApplied = beatActive || slowCurrent < 1f;
    }

    private void RestoreTime()
    {
        Time.fixedDeltaTime = baseFixedDeltaTime;

        if (slowApplied && Time.timeScale > 0f)
            Time.timeScale = 1f;

        slowApplied = false;
        slowCurrent = 1f;
    }

    private IEnumerator FireHeldShots(float delay, bool parryFallback)
    {
        shotPending = true;
        List<RangedEnemy> shooters = new List<RangedEnemy>(heldShooters);
        bool wake = wakeShooters;
        int progressBefore = goalProgress;

        yield return new WaitForSeconds(delay);

        foreach (RangedEnemy shooter in shooters)
        {
            if (shooter != null && player != null)
                shooter.FireAt(player.transform, 0f);
        }

        if (wake)
        {
            foreach (RangedEnemy shooter in shooters)
            {
                if (shooter != null)
                    shooter.WakeUp();
            }
        }

        if (!parryFallback)
            yield break;

        for (float t = 0f; t < parryFallbackTime && activeGoal == TutorialGoal.Parry && goalProgress == progressBefore; t += Time.deltaTime)
            yield return null;

        if (activeGoal == TutorialGoal.Parry && goalProgress == progressBefore)
            goalProgress++;

        shotPending = false;
    }

    private List<Health> ActivateEnemies(TutorialStep step)
    {
        List<Health> enemies = new List<Health>();

        foreach (Health carried in carriedEnemies)
        {
            if (carried != null && !carried.IsDead)
                enemies.Add(carried);
        }

        carriedEnemies.Clear();

        if (step.group != null)
        {
            enemies.AddRange(step.group.GetComponentsInChildren<Health>(true));
            step.group.SetActive(true);
        }

        if (step.spawns == null)
            return enemies;

        Vector3 formationTarget = FormationTarget(step.spawns);

        for (int i = 0; i < step.spawns.Length; i++)
        {
            EnemySpawn spawn = step.spawns[i];
            float angle = (i - (step.spawns.Length - 1) * 0.5f) * step.spawnArc;
            EnemySpawn placed = step.spawnNearPlayer > 0f ? NearPlayer(spawn, step.spawnArc > 0f ? formationTarget : spawn.position, angle, step.spawnNearPlayer) : spawn;
            Health health = placed.Spawn(player.transform.position);
            if (health == null)
                continue;

            if (step.spawnHealthFraction > 0f && step.spawnHealthFraction < 1f)
                health.SetCurrentHealth(Mathf.CeilToInt(health.MaximumHealth * step.spawnHealthFraction));

            if (step.stayHacked)
            {
                foreach (HackableEnemy hackable in health.GetComponentsInChildren<HackableEnemy>())
                    hackable.StayHacked = true;
            }

            enemies.Add(health);
        }

        return enemies;
    }

    private static Vector3 FormationTarget(EnemySpawn[] spawns)
    {
        Vector3 sum = Vector3.zero;

        foreach (EnemySpawn spawn in spawns)
            sum += spawn.position;

        return spawns.Length > 0 ? sum / spawns.Length : Vector3.zero;
    }

    private EnemySpawn NearPlayer(EnemySpawn spawn, Vector3 toward, float angle, float distance)
    {
        Vector3 origin = player.transform.position;
        Vector3 offset = toward - origin;
        offset.y = 0f;

        if (angle == 0f && offset.sqrMagnitude <= distance * distance)
            return spawn;

        if (offset.sqrMagnitude < 0.01f)
            offset = Vector3.forward;

        Vector3 position = origin + Quaternion.Euler(0f, angle, 0f) * offset.normalized * distance;
        position.y = spawn.position.y;
        return new EnemySpawn(spawn.prefab, position, spawn.dormant);
    }

    private bool IsComplete(TutorialStep step, List<Health> enemies)
    {
        if (step.goal != TutorialGoal.None && goalProgress < step.goalCount)
            return false;

        return step.endWhenGoalMet || step.keepEnemiesForNextStep || EnemySpawn.CountAlive(enemies) == 0;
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

    private static void SetCanDie(List<Health> enemies, bool canDie)
    {
        foreach (Health enemy in enemies)
        {
            if (enemy != null)
                enemy.CanDie = canDie;
        }
    }

    private PlayerAbility UnlockedThrough(int index)
    {
        PlayerAbility unlocked = PlayerAbility.None;

        for (int i = 0; i <= index && i < steps.Length; i++)
            unlocked |= steps[i].unlocks;

        return unlocked;
    }

    private void SetUnlocked(PlayerAbility abilities)
    {
        player.DodgeUnlocked = (abilities & PlayerAbility.Dodge) != 0;

        if (combat != null)
            combat.AttackUnlocked = (abilities & PlayerAbility.Attack) != 0;

        if (parry != null)
            parry.ParryUnlocked = (abilities & PlayerAbility.Parry) != 0;

        if (hack != null)
            hack.HackUnlocked = (abilities & PlayerAbility.Hack) != 0;

        if (supercharge != null)
            supercharge.SuperchargeUnlocked = (abilities & PlayerAbility.Supercharge) != 0;
    }

    private void CountGoal(TutorialGoal goal)
    {
        if (activeGoal == goal)
            goalProgress++;
    }

    private void OnDashed()
    {
        if (activeGoal == TutorialGoal.Dodge)
        {
            ReleaseBeat(TutorialGoal.Dodge);

            if (heldShooters.Count > 0 && !shotPending)
            {
                beatFinished = true;
                StartCoroutine(FireHeldShots(dodgeShotDelay, false));
            }
        }

        CountGoal(TutorialGoal.Dodge);
    }
    private void OnParrySucceeded() => CountGoal(TutorialGoal.Parry);

    private void OnAttacked()
    {
        ReleaseBeat(TutorialGoal.Attack);
        CountGoal(TutorialGoal.Attack);
    }

    private void OnParryStarted()
    {
        if (activeGoal != TutorialGoal.Parry)
            return;

        ReleaseBeat(TutorialGoal.Parry);

        if (heldShooters.Count == 0 || shotPending)
            return;

        beatFinished = true;
        StartCoroutine(FireHeldShots(parryShotDelay, true));
    }

    private void OnEnemyHacked()
    {
        ReleaseBeat(TutorialGoal.Hack);
        CountGoal(TutorialGoal.Hack);
    }

    private void OnSuperchargeFired()
    {
        ReleaseBeat(TutorialGoal.Supercharge);
        CountGoal(TutorialGoal.Supercharge);
    }

    private IEnumerator ShowSwapHint()
    {
        CombatHud hud = FindAnyObjectByType<CombatHud>();
        if (hud == null || hud.ModeLabel == null || supercharge == null || string.IsNullOrEmpty(swapHintTop))
            yield break;

        bool swapped = false;
        System.Action onSwap = () => swapped = true;
        supercharge.ModeChanged += onSwap;
        hud.ForceModeVisible = true;

        PickupCallout hint = PickupCallout.CreateForUi(hud.ModeLabel, swapHintTop, swapHintBottom, Resources.Load<Font>(swordCalloutFont), hud.Column);

        for (float t = 0f; t < swapHintDuration && !swapped && hud != null; t += Time.unscaledDeltaTime)
            yield return null;

        if (supercharge != null)
            supercharge.ModeChanged -= onSwap;

        if (hud != null)
            hud.ForceModeVisible = false;

        if (hint != null)
            hint.Hide();
    }

    private void OpenExit()
    {
        foreach (GameObject wall in wallsToRemove)
        {
            if (wall != null)
                Destroy(wall);
        }

        if (exitTrigger != null)
            exitTrigger.SetActive(true);

        StartCoroutine(StageGate.BurnTrees(this, treesToBurn, burnDuration, burnStagger, emberColor, charredColor));
    }

    private void BuildNavMesh()
    {
        NavMeshBuildSource floor = new NavMeshBuildSource
        {
            shape = NavMeshBuildSourceShape.Box,
            size = new Vector3(navMeshSize.x, 0.1f, navMeshSize.y),
            transform = Matrix4x4.Translate(navMeshCenter + Vector3.down * 0.05f),
            area = 0
        };

        Bounds bounds = new Bounds(navMeshCenter, new Vector3(navMeshSize.x, 4f, navMeshSize.y));

        NavMeshData data = NavMeshBuilder.BuildNavMeshData(
            NavMesh.GetSettingsByID(0),
            new List<NavMeshBuildSource> { floor },
            bounds,
            Vector3.zero,
            Quaternion.identity
        );

        navMeshInstance = NavMesh.AddNavMeshData(data);
    }
}

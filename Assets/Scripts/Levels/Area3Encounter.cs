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
    [SerializeField] private string swordTitle = "Rearm";
    [SerializeField] private string swordInstruction = "Take the sword from the clearing.";
    [SerializeField] private string swordCallout = "Pick Up Sword";
    [SerializeField] private string swordCalloutFont = "Fonts/Audiowide-Regular";

    [Header("Tutorial")]
    [SerializeField] private TutorialStep[] steps;
    [SerializeField] private float delayBetweenSteps = 1.5f;
    [SerializeField] private string finishedTitle = "Combat routines restored";
    [SerializeField] private string finishedInstruction = "Rerouting to the front line...";
    [SerializeField] private float finishedPromptDuration = 2.5f;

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
    private TutorialPrompt prompt;
    private PickupCallout swordCalloutUI;
    private NavMeshDataInstance navMeshInstance;

    private bool swordTaken;
    private TutorialGoal activeGoal;
    private int goalProgress;

    private void Awake()
    {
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
        prompt = TutorialPrompt.Create();

        if (player == null)
            return;

        combat = player.GetComponent<PlayerCombat>();
        parry = player.GetComponent<PlayerParry>();
        hack = player.GetComponent<PlayerHack>();
        supercharge = player.GetComponent<Supercharge>();

        player.Dashed += OnDashed;
        if (parry != null) parry.ParrySucceeded += OnParrySucceeded;
        if (hack != null) hack.EnemyHacked += OnEnemyHacked;
        if (supercharge != null) supercharge.Fired += OnSuperchargeFired;

        SetUnlocked(PlayerAbility.None);

        int checkpoint = GameProgress.CheckpointFor(gameObject.scene);
        if (checkpoint == SwordNotTaken)
        {
            prompt.Show(swordTitle, string.Empty, swordInstruction, string.Empty);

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

        if (player == null)
            return;

        player.Dashed -= OnDashed;
        if (parry != null) parry.ParrySucceeded -= OnParrySucceeded;
        if (hack != null) hack.EnemyHacked -= OnEnemyHacked;
        if (supercharge != null) supercharge.Fired -= OnSuperchargeFired;
    }

    private void Update()
    {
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

        bgm.Play(0);

        player.InCombat = true;
    }

    private IEnumerator RunTutorial(int firstStep)
    {
        for (int i = firstStep; i < steps.Length; i++)
        {
            GameProgress.SetCheckpoint(i);
            yield return RunStep(i);

            if (i < steps.Length - 1)
                yield return new WaitForSeconds(delayBetweenSteps);
        }

        GameProgress.SetCheckpoint(steps.Length);
        SetUnlocked(UnlockedThrough(steps.Length - 1));
        prompt.Show(finishedTitle, string.Empty, finishedInstruction, string.Empty);

        GameProgress.CompleteTutorial(UnlockedThrough(steps.Length - 1), nextScene, nextSpawnId);

        OpenExit();

        yield return new WaitForSeconds(finishedPromptDuration);
        prompt.Hide();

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

        List<Health> enemies = ActivateEnemies(step);
        bool protecting = step.protectEnemiesUntilGoal && step.goal != TutorialGoal.None;
        SetCanDie(enemies, !protecting);

        prompt.Show(step.title, step.key, step.instruction, Progress(step, enemies));

        while (!IsComplete(step, enemies))
        {
            if (protecting && goalProgress >= step.goalCount)
            {
                protecting = false;
                SetCanDie(enemies, true);
            }

            prompt.SetProgress(Progress(step, enemies));
            yield return null;
        }

        if (step.endWhenGoalMet)
            DestroyRemaining(enemies);

        player.MovementUnlocked = true;

        activeGoal = TutorialGoal.None;
        prompt.Complete();
    }

    private List<Health> ActivateEnemies(TutorialStep step)
    {
        List<Health> enemies = new List<Health>();

        if (step.group != null)
        {
            enemies.AddRange(step.group.GetComponentsInChildren<Health>(true));
            step.group.SetActive(true);
        }

        if (step.spawns == null)
            return enemies;

        foreach (EnemySpawn spawn in step.spawns)
        {
            Health health = spawn.Spawn(player.transform.position);
            if (health != null)
                enemies.Add(health);
        }

        return enemies;
    }

    private bool IsComplete(TutorialStep step, List<Health> enemies)
    {
        if (step.goal != TutorialGoal.None && goalProgress < step.goalCount)
            return false;

        return step.endWhenGoalMet || EnemySpawn.CountAlive(enemies) == 0;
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

    private string Progress(TutorialStep step, List<Health> enemies)
    {
        if (step.goal != TutorialGoal.None && goalProgress < step.goalCount)
            return $"{goalProgress}/{step.goalCount}";

        if (enemies.Count > 0)
            return $"{enemies.Count - EnemySpawn.CountAlive(enemies)}/{enemies.Count}";

        return string.Empty;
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

    private void OnDashed() => CountGoal(TutorialGoal.Dodge);
    private void OnParrySucceeded() => CountGoal(TutorialGoal.Parry);
    private void OnEnemyHacked() => CountGoal(TutorialGoal.Hack);
    private void OnSuperchargeFired() => CountGoal(TutorialGoal.Supercharge);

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

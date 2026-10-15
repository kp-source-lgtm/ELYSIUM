using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

// Runs before AreaSpawn clears NextSpawnId so a fresh entry can be told apart from a retry.
[DefaultExecutionOrder(-100)]
public class Area3Encounter : MonoBehaviour
{
    private const int SwordNotTaken = -1;

    // Survives the reload after a death so the retry resumes at the lesson the player died on.
    private static int checkpoint = SwordNotTaken;

    [Header("Sword Pickup")]
    [SerializeField] private GameObject pedestalSword;
    [SerializeField] private GameObject playerSword;
    [SerializeField] private GameObject[] objectiveMarkers;
    [SerializeField] private float pickupRadius = 2.5f;
    [SerializeField] private string swordTitle = "Rearm";
    [SerializeField] private string swordInstruction = "Take the sword from the clearing.";

    [Header("Tutorial")]
    [SerializeField] private TutorialStep[] steps;
    [SerializeField] private float delayBetweenSteps = 1.5f;
    [SerializeField] private string finishedTitle = "Combat routines restored";
    [SerializeField] private string finishedInstruction = "Rerouting to the front line...";
    [SerializeField] private float finishedPromptDuration = 2.5f;

    [Header("Next Scene")]
    [SerializeField] private string nextScene = "Assets/Scenes/StartScene.unity";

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

    private PlayerController player;
    private PlayerCombat combat;
    private PlayerParry parry;
    private PlayerHack hack;
    private Supercharge supercharge;
    private TutorialPrompt prompt;
    private NavMeshDataInstance navMeshInstance;

    private bool swordTaken;
    private TutorialGoal activeGoal;
    private int goalProgress;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetCheckpoint()
    {
        checkpoint = SwordNotTaken;
    }

    private void Awake()
    {
        if (!string.IsNullOrEmpty(AreaSpawn.NextSpawnId))
            checkpoint = SwordNotTaken;

        BuildNavMesh();

        foreach (TutorialStep step in steps)
        {
            if (step.group != null)
                step.group.SetActive(false);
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

        if (checkpoint == SwordNotTaken)
        {
            prompt.Show(swordTitle, string.Empty, swordInstruction, string.Empty);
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

        if (pedestalSword != null)
            pedestalSword.SetActive(false);

        if (playerSword != null)
            playerSword.SetActive(true);

        foreach (GameObject marker in objectiveMarkers)
        {
            if (marker != null)
                marker.SetActive(false);
        }

        player.InCombat = true;
    }

    private IEnumerator RunTutorial(int firstStep)
    {
        for (int i = firstStep; i < steps.Length; i++)
        {
            checkpoint = i;
            yield return RunStep(i);
            yield return new WaitForSeconds(delayBetweenSteps);
        }

        checkpoint = steps.Length;
        SetUnlocked(UnlockedThrough(steps.Length - 1));
        prompt.Show(finishedTitle, string.Empty, finishedInstruction, string.Empty);

        yield return BurnOpening();
        yield return new WaitForSeconds(finishedPromptDuration);
        prompt.Hide();

        if (!string.IsNullOrEmpty(nextScene))
        {
            checkpoint = SwordNotTaken;
            AreaSpawn.NextSpawnId = null;
            SceneFader.FadeToScene(nextScene);
        }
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
            if (spawn.prefab == null)
                continue;

            Vector3 facing = player.transform.position - spawn.position;
            facing.y = 0f;
            Quaternion rotation = facing.sqrMagnitude > 0.01f ? Quaternion.LookRotation(facing) : Quaternion.identity;

            GameObject enemy = Instantiate(spawn.prefab, spawn.position, rotation);

            // Disabling the AI before its Start runs leaves the enemy standing where it spawned.
            foreach (EnemyBase brain in enemy.GetComponentsInChildren<EnemyBase>())
            {
                if (spawn.dormant)
                    brain.enabled = false;
                else
                    brain.IgnoreAreaProgress();
            }

            Health health = enemy.GetComponent<Health>();
            if (health != null)
                enemies.Add(health);
        }

        return enemies;
    }

    private bool IsComplete(TutorialStep step, List<Health> enemies)
    {
        if (step.goal != TutorialGoal.None && goalProgress < step.goalCount)
            return false;

        return step.endWhenGoalMet || CountAlive(enemies) == 0;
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
            return $"{enemies.Count - CountAlive(enemies)}/{enemies.Count}";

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

    private static int CountAlive(List<Health> enemies)
    {
        int alive = 0;

        foreach (Health enemy in enemies)
        {
            if (enemy != null && !enemy.IsDead)
                alive++;
        }

        return alive;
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

    private IEnumerator BurnOpening()
    {
        for (int i = 0; i < treesToBurn.Length; i++)
        {
            if (treesToBurn[i] != null)
                StartCoroutine(BurnTree(treesToBurn[i], i * burnStagger));
        }

        yield return new WaitForSeconds(burnDuration + treesToBurn.Length * burnStagger);

        foreach (GameObject wall in wallsToRemove)
        {
            if (wall != null)
                Destroy(wall);
        }
    }

    private IEnumerator BurnTree(Transform tree, float delay)
    {
        yield return new WaitForSeconds(delay);

        List<Material> materials = new List<Material>();
        List<Color> startColors = new List<Color>();

        foreach (Renderer treeRenderer in tree.GetComponentsInChildren<Renderer>())
        {
            foreach (Material material in treeRenderer.materials)
            {
                materials.Add(material);
                startColors.Add(GetColor(material));
            }
        }

        Vector3 startScale = tree.localScale;
        Vector3 burntScale = new Vector3(startScale.x * 0.6f, startScale.y * 0.05f, startScale.z * 0.6f);
        float elapsed = 0f;

        while (elapsed < burnDuration)
        {
            elapsed += Time.deltaTime;
            float progress = Mathf.Clamp01(elapsed / burnDuration);

            for (int i = 0; i < materials.Count; i++)
                SetColor(materials[i], BurnColor(startColors[i], progress));

            float collapse = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.4f, 1f, progress));
            tree.localScale = Vector3.Lerp(startScale, burntScale, collapse);

            yield return null;
        }

        foreach (Material material in materials)
            Destroy(material);

        Destroy(tree.gameObject);
    }

    private Color BurnColor(Color startColor, float progress)
    {
        if (progress < 0.45f)
            return Color.Lerp(startColor, emberColor, progress / 0.45f);

        return Color.Lerp(emberColor, charredColor, (progress - 0.45f) / 0.55f);
    }

    private static Color GetColor(Material material)
    {
        if (material.HasProperty("_BaseColor"))
            return material.GetColor("_BaseColor");

        if (material.HasProperty("_Color"))
            return material.GetColor("_Color");

        return Color.white;
    }

    private static void SetColor(Material material, Color color)
    {
        if (material.HasProperty("_BaseColor"))
            material.SetColor("_BaseColor", color);

        if (material.HasProperty("_Color"))
            material.SetColor("_Color", color);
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

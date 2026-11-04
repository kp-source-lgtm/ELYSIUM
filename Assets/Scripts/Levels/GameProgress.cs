using System;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

public enum EntryReason
{
    NewArea,
    Retry,
    Continue,
    Menu
}

public static class GameProgress
{
    public const int NoCheckpoint = -1;
    private const int NoCarry = -1;

    private const string FileName = "progress.json";

    [Serializable]
    private class SaveData
    {
        public bool tutorialComplete;
        public PlayerAbility unlockedAbilities;
        public string currentScene;
        public string spawnId;
        public int checkpoint = NoCheckpoint;
        public int layout;
        public float runTimeSeconds;
        public bool runActive;
        public bool runFinished;
        public float lastRunSeconds;
        public float bestRunSeconds;
        public int carriedHealth = NoCarry;
        public float carriedCharge = NoCarry;
    }

    private const int CurrentLayout = 3;
    private const string RunStartScene = "Battlefield1";

    private static SaveData data = new SaveData { layout = CurrentLayout };
    private static bool travelled;
    private static bool carryPending;

    public static EntryReason Entry { get; private set; } = EntryReason.NewArea;

    public static string SavePath => Path.Combine(Application.persistentDataPath, FileName);
    public static bool HasSave => File.Exists(SavePath);

    public static bool TutorialComplete => data.tutorialComplete;
    public static PlayerAbility UnlockedAbilities => data.unlockedAbilities;
    public static string CurrentScene => data.currentScene;
    public static string SpawnId => data.spawnId;
    public static int Checkpoint => data.checkpoint;

    public static bool CanContinue => Resolve(data.currentScene) != null;

    public static float RunTimeSeconds => data.runTimeSeconds;
    public static bool RunActive => data.runActive;
    public static bool RunFinished => data.runFinished;
    public static float LastRunSeconds => data.lastRunSeconds;
    public static float BestRunSeconds => data.bestRunSeconds;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetOnPlay()
    {
        Entry = EntryReason.NewArea;
        travelled = false;
        carryPending = false;
        Load();
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    public static void Travel(string scene, string spawnId, EntryReason reason)
    {
        if (string.IsNullOrEmpty(scene))
            return;

        Entry = reason;
        travelled = true;

        if (reason != EntryReason.Retry && !data.runActive && Path.GetFileNameWithoutExtension(scene) == RunStartScene)
            StartRun();

        if (reason == EntryReason.NewArea)
        {
            data.currentScene = scene;
            data.spawnId = spawnId;
            data.checkpoint = NoCheckpoint;
            if (!carryPending)
                ClearCarriedStats();
            Save();
        }

        carryPending = false;

        if (reason == EntryReason.Menu)
            MusicControl.Stop();

        SceneFader.FadeToScene(scene);
    }

    public static void Retry()
    {
        Travel(SceneManager.GetActiveScene().path, data.spawnId, EntryReason.Retry);
    }

    public static bool Continue()
    {
        if (!CanContinue)
            return false;

        Travel(Resolve(data.currentScene), data.spawnId, EntryReason.Continue);
        return true;
    }

    public static bool ShouldSpawnAt(string spawnId)
    {
        return EnteredFromAnotherArea && spawnId == data.spawnId;
    }

    public static bool EnteredFromAnotherArea =>
        travelled && Entry != EntryReason.Retry && !string.IsNullOrEmpty(data.spawnId);

    public static int CheckpointFor(Scene scene)
    {
        if (Entry != EntryReason.Retry && Entry != EntryReason.Continue)
            return NoCheckpoint;

        return IsCurrent(scene) ? data.checkpoint : NoCheckpoint;
    }

    public static void SetCheckpoint(int checkpoint)
    {
        Scene scene = SceneManager.GetActiveScene();
        if (!IsCurrent(scene))
        {
            data.currentScene = scene.path;
            data.spawnId = null;
            ClearCarriedStats();
        }

        data.checkpoint = checkpoint;
        Save();
    }

    public static void CompleteTutorial(PlayerAbility abilities, string nextScene, string nextSpawnId)
    {
        data.tutorialComplete = true;
        data.unlockedAbilities = abilities;
        SetDestination(nextScene, nextSpawnId);
    }

    public static void SetDestination(string scene, string spawnId)
    {
        data.currentScene = scene;
        data.spawnId = spawnId;
        data.checkpoint = NoCheckpoint;
        ClearCarriedStats();
        Save();
    }

    public static void CarryPlayerStats(PlayerController player)
    {
        ClearCarriedStats();
        carryPending = true;

        if (player == null)
            return;

        if (player.TryGetComponent(out Health health) && !health.IsDead && health.CurrentHealth > 0)
            data.carriedHealth = health.CurrentHealth;

        if (player.TryGetComponent(out Supercharge supercharge))
            data.carriedCharge = supercharge.CurrentCharge;

        Save();
    }

    private static void ClearCarriedStats()
    {
        data.carriedHealth = NoCarry;
        data.carriedCharge = NoCarry;
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (!travelled || Entry == EntryReason.Menu || !IsCurrent(scene))
            return;

        PlayerController player = UnityEngine.Object.FindAnyObjectByType<PlayerController>();
        if (player == null)
            return;

        if (Entry != EntryReason.Retry && data.carriedHealth > 0 && player.TryGetComponent(out Health health))
            health.SetCurrentHealth(data.carriedHealth);

        if (data.carriedCharge >= 0f && player.TryGetComponent(out Supercharge supercharge))
            supercharge.SetCharge(data.carriedCharge);
    }

    public static void StartRun()
    {
        data.runTimeSeconds = 0f;
        data.runActive = true;
        data.runFinished = false;
    }

    public static void AddRunTime(float seconds)
    {
        if (data.runActive && seconds > 0f)
            data.runTimeSeconds += seconds;
    }

    public static void FinishRun()
    {
        if (!data.runActive)
            return;

        data.runActive = false;
        data.runFinished = true;
        data.lastRunSeconds = data.runTimeSeconds;
        if (data.bestRunSeconds <= 0f || data.runTimeSeconds < data.bestRunSeconds)
            data.bestRunSeconds = data.runTimeSeconds;
        Save();
    }

    public static void ApplyTo(PlayerController player)
    {
        if (player == null || !data.tutorialComplete)
            return;

        PlayerAbility abilities = data.unlockedAbilities;
        player.DodgeUnlocked = (abilities & PlayerAbility.Dodge) != 0;

        if (player.TryGetComponent(out PlayerCombat combat))
            combat.AttackUnlocked = (abilities & PlayerAbility.Attack) != 0;

        if (player.TryGetComponent(out PlayerParry parry))
            parry.ParryUnlocked = (abilities & PlayerAbility.Parry) != 0;

        if (player.TryGetComponent(out PlayerHack hack))
            hack.HackUnlocked = (abilities & PlayerAbility.Hack) != 0;

        if (player.TryGetComponent(out Supercharge supercharge))
            supercharge.SuperchargeUnlocked = (abilities & PlayerAbility.Supercharge) != 0;
    }

    public static void Save()
    {
        try
        {
            File.WriteAllText(SavePath, JsonUtility.ToJson(data, true));
        }
        catch (Exception exception)
        {
            Debug.LogWarning($"Could not save progress to {SavePath}: {exception.Message}");
        }
    }

    public static void Load()
    {
        data = new SaveData();

        if (!HasSave)
        {
            data.layout = CurrentLayout;
            return;
        }

        try
        {
            JsonUtility.FromJsonOverwrite(File.ReadAllText(SavePath), data);
            MigrateLayout();
        }
        catch (Exception exception)
        {
            Debug.LogWarning($"Could not read progress from {SavePath}: {exception.Message}");
            data = new SaveData { layout = CurrentLayout };
        }
    }

    private static void MigrateLayout()
    {
        if (data.layout >= CurrentLayout)
            return;

        if (data.layout >= 2)
        {
            data.layout = CurrentLayout;
            Save();
            return;
        }

        string scene = data.currentScene ?? string.Empty;
        if (scene.EndsWith("Underbelly.unity") || scene == "Underbelly")
        {
            data.currentScene = scene.Replace("Underbelly", "Tower");
            data.spawnId = data.spawnId == "FromBattlefield" ? "FromUnderbelly" : data.spawnId;
        }
        else if (scene.EndsWith("Tower.unity") || scene == "Tower")
        {
            data.currentScene = scene.Replace("Tower", "Underbelly");
            data.spawnId = data.spawnId == "FromUnderbelly" ? "FromBattlefield" : data.spawnId;
        }

        data.layout = CurrentLayout;
        Save();
    }

    public static void Clear()
    {
        float best = data.bestRunSeconds;
        data = new SaveData { layout = CurrentLayout, bestRunSeconds = best };
        Entry = EntryReason.NewArea;

        if (HasSave)
            File.Delete(SavePath);
    }

    public static void ClearKeepingTutorial()
    {
        bool tutorialComplete = data.tutorialComplete;
        PlayerAbility abilities = data.unlockedAbilities;

        Clear();

        if (!tutorialComplete)
            return;

        data.tutorialComplete = true;
        data.unlockedAbilities = abilities;
        Save();
    }

    public static string Describe()
    {
        return HasSave ? File.ReadAllText(SavePath) : "No save file.";
    }

    private static string Resolve(string scene)
    {
        if (string.IsNullOrEmpty(scene))
            return null;

        if (Application.CanStreamedLevelBeLoaded(scene))
            return scene;

        if (Path.GetFileNameWithoutExtension(scene) == "Battlefield" && Application.CanStreamedLevelBeLoaded("Battlefield1"))
            return "Battlefield1";

        string name = Path.GetFileNameWithoutExtension(scene);
        return Application.CanStreamedLevelBeLoaded(name) ? name : null;
    }

    private static bool IsCurrent(Scene scene)
    {
        string saved = data.currentScene;
        if (string.IsNullOrEmpty(saved))
            return false;

        if (saved == scene.path || saved == scene.name)
            return true;

        string trimmed = saved.EndsWith(".unity") ? saved.Substring(0, saved.Length - 6) : saved;
        return scene.path.EndsWith("/" + trimmed + ".unity") || scene.path == "Assets/" + trimmed + ".unity";
    }
}

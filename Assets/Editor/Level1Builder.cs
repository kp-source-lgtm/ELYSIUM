using System.Collections.Generic;
using System.Linq;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Builds Assets/Scenes/Level1Tutorial/Level1.unity: three stages laid end to end plus an empty boss arena.
// The scene starts as a copy of Area3 so the player, camera, lighting and fog match the tutorial.
public static class Level1Builder
{
    private const string SourceScene = "Assets/Scenes/Level1Tutorial/Area3.unity";
    private const string LevelFolder = "Assets/Scenes/Level1Tutorial";
    private const string LevelScene = LevelFolder + "/Level1.unity";

    private const float SectionLength = 80f;
    private const float HalfWidth = 30f;
    private const int StageCount = 3;
    private const int SectionCount = StageCount + 1; // the last section is the boss arena
    private const float EnemyHeight = 1f;
    // Low enough that walls never block the mouse ray used to pick hack targets.
    private const float WallHeight = 4f;

    private static readonly string[] KeptRoots = { "Player", "Main Camera", "Moonlight", "Dawn Sun", "Area Settings", "Floor" };

    private static GameObject melee;
    private static GameObject ranged;
    private static GameObject controller;
    private static GameObject[] gateTrees;
    private static GameObject[] barricades;
    private static System.Random random;

    [MenuItem("Tools/Late Bloomers/Build Level 1")]
    public static void Build()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;

        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(LevelScene) != null &&
            !EditorUtility.DisplayDialog("Build Level 1",
                "Level1.unity already exists. Rebuild it from scratch? Any changes made to it by hand will be lost.",
                "Rebuild", "Cancel"))
            return;

        if (!LoadPrefabs())
            return;

        random = new System.Random(30019);

        if (!AssetDatabase.IsValidFolder(LevelFolder))
            AssetDatabase.CreateFolder("Assets/Scenes", "Level1Tutorial");

        AssetDatabase.DeleteAsset(LevelScene);
        AssetDatabase.CopyAsset(SourceScene, LevelScene);
        Scene scene = EditorSceneManager.OpenScene(LevelScene, OpenSceneMode.Single);

        GameObject sword = FindPlayerSword(scene);
        GameObject floorTemplate = null;
        GameObject player = null;

        foreach (GameObject root in scene.GetRootGameObjects())
        {
            if (!KeptRoots.Contains(root.name))
                Object.DestroyImmediate(root);
            else if (root.name == "Floor")
                floorTemplate = root;
            else if (root.name == "Player")
                player = root;
            else if (root.name == "Area Settings")
                SetCombatMode(root);
        }

        if (sword != null)
            sword.SetActive(true);

        Vector3 start = new Vector3(0f, player != null ? player.transform.position.y : 1f, 8f);
        if (player != null)
            player.transform.SetPositionAndRotation(start, Quaternion.identity);

        BuildFloor(floorTemplate);
        BuildBoundaries();

        StageGate[] gates = new StageGate[StageCount];
        for (int i = 0; i < StageCount; i++)
            gates[i] = BuildGate(i, SectionLength * (i + 1));

        StageDirector[] stages = new StageDirector[StageCount];
        for (int i = 0; i < StageCount; i++)
            stages[i] = BuildStage(i, start.y, i > 0 ? gates[i - 1] : null, gates[i]);

        var bossArena = new GameObject("Boss Arena (step 3)");
        bossArena.transform.position = new Vector3(0f, 0f, SectionLength * StageCount + SectionLength * 0.5f);

        var navigationObject = new GameObject("Navigation");
        NavMeshSurface surface = navigationObject.AddComponent<NavMeshSurface>();
        surface.collectObjects = CollectObjects.All;
        surface.useGeometry = UnityEngine.AI.NavMeshCollectGeometry.PhysicsColliders;
        surface.layerMask = LayerMask.GetMask("Default", "Environment");

        var directorObject = new GameObject("Level Director");
        LevelDirector director = directorObject.AddComponent<LevelDirector>();
        director.EditorSetup(stages, sword, surface);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AddToBuildSettings();

        Debug.Log("Level 1 built at " + LevelScene);
    }

    private static bool LoadPrefabs()
    {
        melee = Load("Assets/Prefab/MeleeEnemy.prefab");
        ranged = Load("Assets/Prefab/RangedEnemy.prefab");
        controller = Load("Assets/Prefab/ControllerEnemy.prefab");
        gateTrees = new[]
        {
            Load("Assets/Prefab/Environment/PT_Fruit_Tree_01_green.prefab"),
            Load("Assets/Prefab/Environment/PT_Pine_Tree_03_green.prefab"),
            Load("Assets/Prefab/Environment/PT_Fruit_Tree_01_apples.prefab"),
        };
        barricades = new[]
        {
            Load("Assets/ithappy/Military_Free/Prefabs/Decorations/Hedgehog_001.prefab"),
            Load("Assets/ithappy/Military_Free/Prefabs/Decorations/Barrier_007.prefab"),
        };

        return melee != null && ranged != null && controller != null
            && gateTrees.All(p => p != null) && barricades.All(p => p != null);
    }

    private static GameObject Load(string path)
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (prefab == null)
            Debug.LogError("Level1Builder could not find " + path);
        return prefab;
    }

    private static GameObject FindPlayerSword(Scene scene)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            Area3Encounter encounter = root.GetComponentInChildren<Area3Encounter>(true);
            if (encounter != null)
                return new SerializedObject(encounter).FindProperty("playerSword").objectReferenceValue as GameObject;
        }

        return null;
    }

    private static void SetCombatMode(GameObject areaSettings)
    {
        AreaState state = areaSettings.GetComponent<AreaState>();
        if (state == null)
            return;

        var serialized = new SerializedObject(state);
        serialized.FindProperty("mode").enumValueIndex = (int)AreaState.Mode.Combat;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    // The tutorial floor is one 80x80 plane, so the level uses one copy per section.
    private static void BuildFloor(GameObject template)
    {
        if (template == null)
        {
            Debug.LogError("Level1Builder could not find the Floor in " + SourceScene);
            return;
        }

        var floors = new GameObject("Floors");

        for (int i = 0; i < SectionCount; i++)
        {
            GameObject floor = Object.Instantiate(template, floors.transform);
            floor.name = "Floor " + (i + 1);
            floor.transform.position = new Vector3(0f, 0f, SectionLength * i + SectionLength * 0.5f);
        }

        Object.DestroyImmediate(template);
    }

    private static void BuildBoundaries()
    {
        var boundaries = new GameObject("Boundaries");
        float length = SectionLength * SectionCount;

        AddWall(boundaries.transform, "West Wall", new Vector3(-HalfWidth - 0.5f, WallHeight * 0.5f, length * 0.5f), new Vector3(1f, WallHeight, length));
        AddWall(boundaries.transform, "East Wall", new Vector3(HalfWidth + 0.5f, WallHeight * 0.5f, length * 0.5f), new Vector3(1f, WallHeight, length));
        AddWall(boundaries.transform, "South Wall", new Vector3(0f, WallHeight * 0.5f, -0.5f), new Vector3(HalfWidth * 2f, WallHeight, 1f));
        AddWall(boundaries.transform, "North Wall", new Vector3(0f, WallHeight * 0.5f, length + 0.5f), new Vector3(HalfWidth * 2f, WallHeight, 1f));
    }

    private static GameObject AddWall(Transform parent, string name, Vector3 position, Vector3 size)
    {
        var wall = new GameObject(name);
        wall.transform.SetParent(parent, false);
        wall.transform.position = position;
        wall.AddComponent<BoxCollider>().size = size;
        return wall;
    }

    // A tree line with an invisible wall behind it, plus a barricade that rises later to seal it.
    private static StageGate BuildGate(int index, float z)
    {
        var gateObject = new GameObject("Gate " + (index + 1));
        gateObject.transform.position = new Vector3(0f, 0f, z);

        var treeRoot = new GameObject("Trees");
        treeRoot.transform.SetParent(gateObject.transform, false);
        var trees = new List<Transform>();

        for (float x = -HalfWidth + 1.5f; x <= HalfWidth - 1.5f; x += 3.5f)
        {
            GameObject tree = Place(gateTrees[trees.Count % gateTrees.Length], treeRoot.transform,
                new Vector3(x + Range(-0.6f, 0.6f), 0f, Range(-0.8f, 0.8f)));
            tree.transform.localScale *= Range(0.95f, 1.25f);
            trees.Add(tree.transform);
        }

        GameObject wall = AddWall(gateObject.transform, "Gate Wall", Vector3.zero, new Vector3(HalfWidth * 2f, WallHeight, 2f));
        wall.transform.localPosition = new Vector3(0f, WallHeight * 0.5f, 0f);

        var seal = new GameObject("Seal");
        seal.transform.SetParent(gateObject.transform, false);
        var sealCollider = seal.AddComponent<BoxCollider>();
        sealCollider.center = new Vector3(0f, WallHeight * 0.5f, 0f);
        sealCollider.size = new Vector3(HalfWidth * 2f, WallHeight, 1.5f);

        int count = 0;
        for (float x = -HalfWidth + 2f; x <= HalfWidth - 2f; x += 4f)
            Place(barricades[count++ % barricades.Length], seal.transform, new Vector3(x, 0f, 0f));

        seal.SetActive(false);

        StageGate gate = gateObject.AddComponent<StageGate>();
        gate.EditorSetup(trees.ToArray(), new[] { wall }, seal);
        return gate;
    }

    private static StageDirector BuildStage(int index, float playerHeight, StageGate entry, StageGate exit)
    {
        float zStart = SectionLength * index;

        var stageObject = new GameObject("Stage " + (index + 1));
        stageObject.layer = LayerMask.NameToLayer("Ignore Raycast");

        // The trigger starts a few units past the gate so the seal never rises on top of the player.
        var trigger = stageObject.AddComponent<BoxCollider>();
        trigger.isTrigger = true;
        float triggerStart = zStart + 6f;
        float triggerEnd = zStart + SectionLength - 2f;
        trigger.center = new Vector3(0f, 2f, (triggerStart + triggerEnd) * 0.5f);
        trigger.size = new Vector3(HalfWidth * 2f, 4f, triggerEnd - triggerStart);

        var respawn = new GameObject("Respawn Point");
        respawn.transform.SetParent(stageObject.transform, false);
        respawn.transform.position = new Vector3(0f, playerHeight, zStart + 9f);

        StageDirector stage = stageObject.AddComponent<StageDirector>();
        StageInfo info = Stages[index];
        stage.EditorSetup(info.Title, info.Description, info.Waves(zStart), entry, exit, respawn.transform);
        return stage;
    }

    private static GameObject Place(GameObject prefab, Transform parent, Vector3 localPosition)
    {
        var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        instance.transform.localPosition = localPosition;
        instance.transform.localRotation = Quaternion.Euler(0f, Range(0f, 360f), 0f);
        return instance;
    }

    private static float Range(float min, float max)
    {
        return min + (float)random.NextDouble() * (max - min);
    }

    private static void AddToBuildSettings()
    {
        List<EditorBuildSettingsScene> scenes = EditorBuildSettings.scenes.ToList();
        if (scenes.Any(s => s.path == LevelScene))
            return;

        scenes.Add(new EditorBuildSettingsScene(LevelScene, true));
        EditorBuildSettings.scenes = scenes.ToArray();
    }

    // ----- Stage content -----
    // Positions are (x, distance into the stage). x runs from -30 to 30 and the player enters at 0.

    private struct StageInfo
    {
        public string Title;
        public string Description;
        public System.Func<float, StageWave[]> Waves;
    }

    private static readonly StageInfo[] Stages =
    {
        new StageInfo
        {
            Title = "Stage 1 - Orchard Edge",
            Description = "Machines are waking up among the trees. Cut them down.",
            Waves = z => new[]
            {
                Wave(0, 1.5f, z, M(-8, 40), M(8, 40), M(0, 48), M(-4, 54)),
                Wave(1, 1f, z, M(-20, 30), M(20, 30), M(0, 62), R(-12, 64), R(12, 64)),
                Wave(1, 1f, z, M(-26, 22), M(26, 22), M(-26, 48), M(26, 48), R(0, 70), R(-16, 70)),
            },
        },
        new StageInfo
        {
            Title = "Stage 2 - Overrun Outpost",
            Description = "Controllers hold the outpost. Hack them before their fields land.",
            Waves = z => new[]
            {
                Wave(0, 1.5f, z, M(-10, 36), M(10, 36), R(-18, 56), R(18, 56), C(0, 60)),
                Wave(2, 1f, z, M(-24, 26), M(24, 26), M(-24, 52), M(24, 52), C(-12, 66), C(12, 66)),
                Wave(1, 1f, z, Ring(0, 40, 14, 4).Concat(new[] { R(-20, 68), R(0, 72), R(20, 68), C(0, 28) }).ToArray()),
            },
        },
        new StageInfo
        {
            Title = "Stage 3 - The Ruins",
            Description = "The signal is strongest here. Survive the onslaught.",
            Waves = z => new[]
            {
                Wave(0, 1.5f, z, M(-12, 30), M(0, 34), M(12, 30), R(-20, 56), R(20, 56), R(0, 62)),
                Wave(2, 1f, z, M(-26, 20), M(26, 20), M(-26, 50), M(26, 50), C(-10, 60), C(10, 60), R(0, 70)),
                Wave(2, 1f, z, Ring(0, 42, 16, 6).Concat(new[] { R(-22, 70), R(22, 70), R(0, 74), C(-18, 30), C(18, 30) }).ToArray()),
                Wave(2, 1f, z, M(-8, 70), M(8, 70), M(-8, 20), M(8, 20), R(-24, 40), R(24, 40), C(0, 55)),
            },
        },
    };

    private struct Spot
    {
        public GameObject Prefab;
        public float X;
        public float Z;
    }

    private static Spot M(float x, float z) => new Spot { Prefab = melee, X = x, Z = z };
    private static Spot R(float x, float z) => new Spot { Prefab = ranged, X = x, Z = z };
    private static Spot C(float x, float z) => new Spot { Prefab = controller, X = x, Z = z };

    // Melee enemies evenly spaced on a circle, for waves that surround the player.
    private static Spot[] Ring(float x, float z, float radius, int count)
    {
        var spots = new Spot[count];
        for (int i = 0; i < count; i++)
        {
            float angle = i * Mathf.PI * 2f / count;
            spots[i] = M(x + Mathf.Cos(angle) * radius, z + Mathf.Sin(angle) * radius);
        }
        return spots;
    }

    private static StageWave Wave(int startWhenRemaining, float delay, float zStart, params Spot[] spots)
    {
        return new StageWave
        {
            startWhenRemaining = startWhenRemaining,
            delay = delay,
            spawns = spots
                .Select(s => new EnemySpawn(s.Prefab, new Vector3(s.X, EnemyHeight, zStart + s.Z)))
                .ToArray(),
        };
    }
}

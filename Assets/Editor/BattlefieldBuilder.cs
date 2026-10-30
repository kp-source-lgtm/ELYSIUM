using System.Collections.Generic;
using System.Linq;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class BattlefieldBuilder
{
    private const string SourceScene = "Assets/Scenes/Level1Tutorial/Area3.unity";
    private const string LevelFolder = "Assets/Scenes/Level1Tutorial";
    private const string LevelScene = LevelFolder + "/Battlefield.unity";
    private const string NextScene = "Assets/Scenes/Level1Tutorial/Underbelly.unity";
    private const string NextSpawnId = "FromBattlefield";
    private const string EntrySpawnId = "FromArea3";
    private const string FallbackScene = "Assets/Scenes/Level1Tutorial/SceneElevator.unity";
    private const string Area2Scene = "Assets/Scenes/Level1Tutorial/Area2.unity";
    private const string MaterialFolder = "Assets/Materials/Battlefield";

    private const float Length = 240f;
    private const float HalfWidth = 35f;
    private const float WallHeight = 4f;
    private const float EnemyHeight = 1f;
    private const float GateX = 215f;
    private const float GateOpening = 8f;

    private static readonly float[] StageStarts = { 0f, 75f, 150f };
    private static readonly float[] StageEnds = { 75f, 150f, GateX };

    private static readonly string[] KeptRoots = { "Player", "Main Camera", "Dawn Sun", "Moonlight", "Area Settings", "Floor", "Sword Beam" };

    private static GameObject melee;
    private static GameObject ranged;
    private static GameObject controller;
    private static GameObject[] edgeTrees;
    private static GameObject[] rocks;
    private static GameObject stump;
    private static GameObject logs;
    private static GameObject barrier;
    private static GameObject hedgehog;
    private static GameObject barrel;
    private static GameObject tower;
    private static GameObject hummer;
    private static GameObject helicopter;
    private static GameObject machineGun;
    private static GameObject tank;
    private static GameObject tankTower;
    private static GameObject tankGun;
    private static GameObject[] tankParts;
    private static GameObject robot;

    private static Material panel;
    private static Material metal;
    private static Material rust;
    private static Material trim;
    private static Material hazard;
    private static Material neon;
    private static Material neonDead;
    private static Material screen;
    private static Material mechRust;
    private static Material hackGlow;
    private static Material warningLamp;

    private static Material charcoal;
    private static Material towerConcrete;
    private static Material towerConcreteDark;
    private static Material towerMegaPanel;
    private static Material towerMegaTrim;
    private static Material towerHazard;
    private static Material towerRust;
    private static Material towerRoots;
    private static Material towerWetStain;
    private static Material towerSlime;
    private static Material towerMetal;
    private static Material towerNeonDead;
    private static GameObject grassTuft;
    private static Material pylonCore;
    private static AnimationClip robotPose;

    private static readonly List<Vector4> clearCircles = new List<Vector4>();
    private static readonly List<Rect> clearRects = new List<Rect>();

    private static readonly string[] SkippedSourceRoots =
    {
        "Main Camera", "Player", "Floor", "Area Settings", "Dawn Sun", "Moonlight", "Sword Beam", "Post Processing",
        "Invisible Boundary", "Invisible Walls", "Black Boundary", "Area3 Encounter", "Area3 Wave 1", "Area3 Wave 2",
        "Pool and Waterfall", "Rock Barrier", "CliffWall", "CliffWall1", "Stan", "building-02", "Billboard 2",
    };

    private static readonly string[] EnvironmentBehaviours =
    {
        "FoliageField", "FlickerLamp", "DustMotes", "WaterPool", "WaterfallMist", "ExhaustFan", "WaterTrickle",
        "Butterflies", "FallingLeaves", "RendererTint",
    };

    private static System.Random random;

    [MenuItem("Tools/Late Bloomers/Build Battlefield")]
    public static void Build()
    {
        if (!Application.isBatchMode)
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(LevelScene) != null &&
                !EditorUtility.DisplayDialog("Build Battlefield",
                    "Battlefield.unity already exists. Rebuild it from scratch? Any changes made to it by hand will be lost.",
                    "Rebuild", "Cancel"))
                return;
        }

        if (!LoadAssets())
            return;

        random = new System.Random(30019);
        clearCircles.Clear();
        clearRects.Clear();

        if (!AssetDatabase.IsValidFolder(LevelFolder))
            AssetDatabase.CreateFolder("Assets/Scenes", "Level1Tutorial");

        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(LevelScene) != null)
        {
            System.IO.File.Copy(SourceScene, LevelScene, true);
            AssetDatabase.ImportAsset(LevelScene, ImportAssetOptions.ForceUpdate);
        }
        else
        {
            AssetDatabase.CopyAsset(SourceScene, LevelScene);
        }
        Scene scene = EditorSceneManager.OpenScene(LevelScene, OpenSceneMode.Single);

        GameObject sword = FindPlayerSword(scene);
        KeepPostProcessing(scene);

        GameObject floorTemplate = null;
        GameObject player = null;

        foreach (GameObject root in scene.GetRootGameObjects())
        {
            if (root.name == "Post Processing")
                continue;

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

        float playerHeight = player != null ? player.transform.position.y : 1f;
        Vector3 start = new Vector3(4f, playerHeight, 0f);
        if (player != null)
            player.transform.SetPositionAndRotation(start, Quaternion.Euler(0f, 90f, 0f));

        BuildFloor(floorTemplate);
        BuildBoundaries();
        BuildEntry(playerHeight);
        BuildEdges();

        StageGate firstGate = BuildTreeGate("Gate 1", StageEnds[0]);
        StageGate secondGate = BuildTreeGate("Gate 2", StageEnds[1]);
        StageGate blastGate = BuildBlastGate();

        DressOldLine();
        DressCommandPost();
        DressGraveyard();
        RelayPylon[] pylons = BuildPylons();
        BuildExit();
        BuildDawnEnvironment(scene);

        StageDirector[] stages =
        {
            BuildStage(0, playerHeight, null, firstGate),
            BuildStage(1, playerHeight, firstGate, secondGate),
            BuildStage(2, playerHeight, secondGate, blastGate),
        };
        stages[2].EditorSetupObjectives(pylons, "Relays disabled");
        SlowReinforcements(stages[2]);

        GameObject handDressing = new GameObject("Hand Dressing");
        new GameObject("Small Props").transform.SetParent(handDressing.transform, false);

        GameObject navigationObject = new GameObject("Navigation");
        NavMeshSurface surface = navigationObject.AddComponent<NavMeshSurface>();
        surface.collectObjects = CollectObjects.All;
        surface.useGeometry = UnityEngine.AI.NavMeshCollectGeometry.PhysicsColliders;
        surface.layerMask = LayerMask.GetMask("Default", "Environment");

        GameObject directorObject = new GameObject("Level Director");
        LevelDirector director = directorObject.AddComponent<LevelDirector>();
        director.EditorSetup(stages, sword, surface);
        SerializedObject serializedDirector = new SerializedObject(director);
        serializedDirector.FindProperty("finishedTitle").stringValue = "Level 1 cleared";
        serializedDirector.FindProperty("finishedDescription").stringValue = "The gate stands open. The signal is coming from below...";
        serializedDirector.ApplyModifiedPropertiesWithoutUndo();

        Dress();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);

        PointArea3AtBattlefield();
        AddToBuildSettings();
        Verify();

        Debug.Log("Battlefield built at " + LevelScene);
    }

    private static bool LoadAssets()
    {
        melee = Load<GameObject>("Assets/Prefab/MeleeEnemy.prefab");
        ranged = Load<GameObject>("Assets/Prefab/RangedEnemy.prefab");
        controller = Load<GameObject>("Assets/Prefab/ControllerEnemy (1).prefab");

        edgeTrees = new[]
        {
            Load<GameObject>("Assets/Prefab/Environment/PT_Pine_Tree_03_green.prefab"),
            Load<GameObject>("Assets/Prefab/Environment/PT_Fruit_Tree_01_green.prefab"),
            Load<GameObject>("Assets/Prefab/Environment/PT_Fruit_Tree_01_apples.prefab"),
            Load<GameObject>("Assets/Prefab/Environment/PT_Fruit_Tree_01_pears.prefab"),
        };
        rocks = new[]
        {
            Load<GameObject>("Assets/Prefab/Environment/PT_Generic_Rock_01.prefab"),
            Load<GameObject>("Assets/Prefab/Environment/PT_Menhir_Rock_02.prefab"),
            Load<GameObject>("Assets/Prefab/Environment/PT_River_Rock_Pile_02.prefab"),
        };
        stump = Load<GameObject>("Assets/Prefab/Environment/PT_Fruit_Tree_01_stump.prefab");
        logs = Load<GameObject>("Assets/Prefab/Environment/PT_Fruit_Tree_01_logs.prefab");

        const string Military = "Assets/ithappy/Military_Free/Prefabs/";
        barrier = Load<GameObject>(Military + "Decorations/Barrier_007.prefab");
        hedgehog = Load<GameObject>(Military + "Decorations/Hedgehog_001.prefab");
        barrel = Load<GameObject>(Military + "Decorations/Barrel_005.prefab");
        tower = Load<GameObject>(Military + "Buildings/Tower_003.prefab");
        hummer = Load<GameObject>(Military + "Vehicles/Hummer_003.prefab");
        helicopter = Load<GameObject>(Military + "Vehicles/Helicopter_001.prefab");
        machineGun = Load<GameObject>(Military + "Vehicles/Machine_gun_005.prefab");
        tank = Load<GameObject>(Military + "Vehicles/Tank_006.prefab");
        tankTower = Load<GameObject>(Military + "Vehicles/Tank_tower_006.prefab");
        tankGun = Load<GameObject>(Military + "Vehicles/Tank_gun_006.prefab");
        tankParts = new[]
        {
            Load<GameObject>(Military + "Vehicles/Tank_006_L_Tread_001.prefab"),
            Load<GameObject>(Military + "Vehicles/Tank_006_Wheel_L_001.prefab"),
            Load<GameObject>(Military + "Vehicles/Tank_006_Wheel_R_002.prefab"),
            Load<GameObject>(Military + "Vehicles/Wheel_001_L.prefab"),
        };

        robot = Load<GameObject>("Assets/Robot1F_Workshop_3D/Prefabs/Robot1.prefab");

        const string Factory = "Assets/Materials/Scenetest2/";
        panel = Load<Material>(Factory + "S2Panel.mat");
        metal = Load<Material>(Factory + "S2Metal.mat");
        rust = Load<Material>(Factory + "S2Rust.mat");
        trim = Load<Material>(Factory + "S2Trim.mat");
        hazard = Load<Material>(Factory + "S2Hazard.mat");
        neon = Load<Material>(Factory + "S2Neon.mat");
        neonDead = Load<Material>(Factory + "S2NeonDead.mat");
        screen = Load<Material>(Factory + "S2Screen.mat");
        mechRust = Load<Material>("Assets/ImportedPrefabs/Textures/Environment/Materials/MechRustOvergrown.mat");
        hackGlow = Load<Material>("Assets/Materials/HackedEnemyMaterial.mat");
        warningLamp = AssetDatabase.LoadAssetAtPath<Material>(Factory + "S2WarningLamp.mat") ?? neon;
        charcoal = Load<Material>("Assets/Materials/Level1Dawn/DawnCharcoal.mat");
        towerConcrete = Load<Material>("Assets/Materials/TestSceneTower/TowerConcrete.mat");
        towerConcreteDark = Load<Material>("Assets/Materials/TestSceneTower/TowerConcreteDark.mat");
        towerMegaPanel = Load<Material>("Assets/Materials/TestSceneTower/TowerMegaPanel.mat");
        towerMegaTrim = Load<Material>("Assets/Materials/TestSceneTower/TowerMegaTrim.mat");
        towerHazard = Load<Material>("Assets/Materials/TestSceneTower/TowerHazardStripe.mat");
        towerRust = Load<Material>("Assets/Materials/TestSceneTower/TowerRust.mat");
        towerRoots = Load<Material>("Assets/Materials/TestSceneTower/TowerRoots.mat");
        towerWetStain = Load<Material>("Assets/Materials/TestSceneTower/TowerWetStain.mat");
        towerSlime = Load<Material>("Assets/Materials/TestSceneTower/TowerSlime.mat");
        towerMetal = Load<Material>("Assets/Materials/TestSceneTower/TowerMetal.mat");
        towerNeonDead = Load<Material>("Assets/Materials/TestSceneTower/TowerNeonDead.mat");
        grassTuft = Load<GameObject>("Assets/Prefab/Environment/PT_Grass_02.prefab");
        robotPose = AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Robot1F_Workshop_3D/Animation/Idle_1.anim");
        pylonCore = EnvironmentMaterial("PylonCore", hackGlow, new Color(0.45f, 0.95f, 1f));
        pylonCore.SetFloat("_AmbientStrength", 1f);
        pylonCore.SetFloat("_SpecularStrength", 0.6f);
        EditorUtility.SetDirty(pylonCore);

        Object[] required =
        {
            melee, ranged, controller, stump, logs, barrier, hedgehog, barrel, tower, hummer, helicopter, machineGun,
            tank, tankTower, tankGun, robot, charcoal, grassTuft, towerMegaPanel, towerMegaTrim, towerMetal,
            panel, metal, rust, trim, hazard, neon, neonDead, screen, mechRust, hackGlow,
        };

        return required.All(o => o != null)
            && edgeTrees.All(o => o != null) && rocks.All(o => o != null)
            && tankParts.All(o => o != null);
    }

    private static T Load<T>(string path) where T : Object
    {
        T asset = AssetDatabase.LoadAssetAtPath<T>(path);
        if (asset == null)
            Debug.LogError("BattlefieldBuilder could not find " + path);
        return asset;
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

    private static void KeepPostProcessing(Scene scene)
    {
        GameObject holder = new GameObject("Post Processing");

        foreach (GameObject root in scene.GetRootGameObjects())
        {
            if (KeptRoots.Contains(root.name) || root == holder)
                continue;

            foreach (Component component in root.GetComponentsInChildren<Component>(true))
            {
                if (component == null || component.transform == root.transform)
                    continue;

                string typeName = component.GetType().Name;
                if (typeName == "PostProcessVolume" || typeName == "Volume")
                    component.transform.SetParent(holder.transform, true);
            }

            foreach (Component component in root.GetComponents<Component>())
            {
                string typeName = component != null ? component.GetType().Name : string.Empty;
                if (typeName == "PostProcessVolume" || typeName == "Volume")
                    root.transform.SetParent(holder.transform, true);
            }
        }
    }

    private static void SetCombatMode(GameObject areaSettings)
    {
        AreaState state = areaSettings.GetComponent<AreaState>();
        if (state == null)
            return;

        SerializedObject serialized = new SerializedObject(state);
        serialized.FindProperty("mode").enumValueIndex = (int)AreaState.Mode.Combat;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void BuildFloor(GameObject template)
    {
        if (template == null)
        {
            Debug.LogError("BattlefieldBuilder could not find the Floor in " + SourceScene);
            return;
        }

        GameObject floors = new GameObject("Floors");

        for (int i = 0; i < 3; i++)
        {
            GameObject floor = Object.Instantiate(template, floors.transform);
            floor.name = "Floor " + (i + 1);
            floor.transform.position = new Vector3(40f + 80f * i, template.transform.position.y, 0f);

            foreach (Renderer renderer in floor.GetComponentsInChildren<Renderer>())
                renderer.enabled = false;
        }

        Object.DestroyImmediate(template);
    }

    private static void BuildBoundaries()
    {
        GameObject boundaries = new GameObject("Boundaries");

        AddWall(boundaries.transform, "South Wall", new Vector3(Length * 0.5f, WallHeight * 0.5f, -HalfWidth - 0.5f), new Vector3(Length, WallHeight, 1f));
        AddWall(boundaries.transform, "North Wall", new Vector3(Length * 0.5f, WallHeight * 0.5f, HalfWidth + 0.5f), new Vector3(Length, WallHeight, 1f));
        AddWall(boundaries.transform, "West Wall", new Vector3(-0.5f, WallHeight * 0.5f, 0f), new Vector3(1f, WallHeight, HalfWidth * 2f));
        AddWall(boundaries.transform, "East Wall", new Vector3(Length + 0.5f, WallHeight * 0.5f, 0f), new Vector3(1f, WallHeight, HalfWidth * 2f));
    }

    private static GameObject AddWall(Transform parent, string name, Vector3 position, Vector3 size)
    {
        GameObject wall = new GameObject(name);
        wall.transform.SetParent(parent, false);
        wall.transform.position = position;
        wall.AddComponent<BoxCollider>().size = size;
        return wall;
    }

    private static void BuildEntry(float playerHeight)
    {
        GameObject entry = new GameObject("Entry - Burned Gap");

        GameObject spawn = new GameObject("Spawn From Area3");
        spawn.transform.SetParent(entry.transform, false);
        spawn.transform.position = new Vector3(4f, playerHeight, 0f);
        AreaSpawn areaSpawn = spawn.AddComponent<AreaSpawn>();
        SerializedObject serializedSpawn = new SerializedObject(areaSpawn);
        serializedSpawn.FindProperty("spawnId").stringValue = EntrySpawnId;
        serializedSpawn.ApplyModifiedPropertiesWithoutUndo();

        for (float z = -HalfWidth + 1.5f; z <= HalfWidth - 1.5f; z += 2.6f)
        {
            if (Mathf.Abs(z) < 5f)
                continue;

            GameObject charred = Place(Mathf.Abs(z) < 14f ? stump : edgeTrees[0], entry.transform, new Vector3(1.5f + Range(-0.5f, 0.5f), 0f, z + Range(-0.4f, 0.4f)));
            if (Mathf.Abs(z) < 14f)
                charred.transform.localScale *= Range(1.1f, 1.5f);
        }

        Place(logs, entry.transform, new Vector3(6f, 0f, 5.5f));
        Place(logs, entry.transform, new Vector3(7f, 0f, -6f));
    }

    private static void BuildEdges()
    {
        GameObject edges = new GameObject("Edge Trees");

        for (float x = 6f; x < GateX - 4f; x += Range(5f, 8f))
        {
            foreach (float side in new[] { -1f, 1f })
            {
                float z = side * (HalfWidth - Range(1f, 3.5f));
                GameObject tree = Place(edgeTrees[random.Next(edgeTrees.Length)], edges.transform, new Vector3(x + Range(-1.5f, 1.5f), 0f, z));
                tree.transform.localScale *= Range(0.9f, 1.3f);

                if (random.NextDouble() < 0.45)
                    Place(rocks[random.Next(rocks.Length)], edges.transform, new Vector3(x + Range(-2f, 2f), 0f, side * (HalfWidth - Range(4f, 7f))));
            }
        }
    }

    private static StageGate BuildTreeGate(string name, float x)
    {
        GameObject gateObject = new GameObject(name);
        gateObject.transform.position = new Vector3(x, 0f, 0f);

        GameObject treeRoot = new GameObject("Trees");
        treeRoot.transform.SetParent(gateObject.transform, false);
        List<Transform> trees = new List<Transform>();

        for (float z = -HalfWidth + 1.5f; z <= HalfWidth - 1.5f; z += 3.5f)
        {
            GameObject tree = Place(edgeTrees[trees.Count % 3], treeRoot.transform, new Vector3(Range(-0.8f, 0.8f), 0f, z + Range(-0.6f, 0.6f)));
            tree.transform.localScale *= Range(0.95f, 1.25f);
            trees.Add(tree.transform);
        }

        GameObject wall = AddWall(gateObject.transform, "Gate Wall", Vector3.zero, new Vector3(2f, WallHeight, HalfWidth * 2f));
        wall.transform.localPosition = new Vector3(0f, WallHeight * 0.5f, 0f);

        GameObject seal = new GameObject("Seal");
        seal.transform.SetParent(gateObject.transform, false);
        BoxCollider sealCollider = seal.AddComponent<BoxCollider>();
        sealCollider.center = new Vector3(0f, WallHeight * 0.5f, 0f);
        sealCollider.size = new Vector3(1.5f, WallHeight, HalfWidth * 2f);

        int count = 0;
        for (float z = -HalfWidth + 2f; z <= HalfWidth - 2f; z += 4f)
        {
            GameObject block = Place(count++ % 2 == 0 ? hedgehog : barrier, seal.transform, new Vector3(0f, 0f, z));
            block.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
        }

        seal.SetActive(false);

        StageGate gate = gateObject.AddComponent<StageGate>();
        gate.EditorSetup(trees.ToArray(), new[] { wall }, seal);
        return gate;
    }

    private static StageGate BuildBlastGate()
    {
        GameObject gateObject = new GameObject("Blast Gate");
        gateObject.transform.position = new Vector3(GateX, 0f, 0f);
        Transform root = gateObject.transform;

        float wallLength = HalfWidth - GateOpening - 1.25f;
        float wallCenter = GateOpening + 1.25f + wallLength * 0.5f;


        foreach (float side in new[] { -1f, 1f })
        {
            string label = side < 0f ? "South" : "North";
            Transform wall = Block(root, label + " Wall", new Vector3(0f, 7f, side * wallCenter), new Vector3(3f, 14f, wallLength), towerMegaPanel, true).transform;
            Block(root, label + " Wall Cap", new Vector3(0f, 14.2f, side * wallCenter), new Vector3(3.6f, 0.5f, wallLength + 0.4f), towerMegaTrim, false);
            Block(root, label + " Trim Low", new Vector3(-1.58f, 4.5f, side * wallCenter), new Vector3(0.18f, 0.35f, wallLength), towerMegaTrim, false);
            Block(root, label + " Trim High", new Vector3(-1.58f, 10f, side * wallCenter), new Vector3(0.18f, 0.35f, wallLength), towerMegaTrim, false);
            Block(root, label + " Base Hazard", new Vector3(-1.56f, 1.6f, side * wallCenter), new Vector3(0.08f, 0.7f, wallLength), towerHazard, false);

            for (float z = GateOpening + 3.5f; z < HalfWidth - 1.5f; z += 4f)
            {
                Block(root, label + " Panel Inset", new Vector3(-1.53f, 7.25f, side * z), new Vector3(0.08f, 4.8f, 3.4f), towerConcrete, false);
                Block(root, label + " Panel Inset Low", new Vector3(-1.53f, 2.9f, side * z), new Vector3(0.08f, 2.2f, 3.4f), towerConcrete, false);
                Block(root, label + " Rib", new Vector3(-1.72f, 7f, side * (z + 2f)), new Vector3(0.45f, 12f, 0.5f), towerRust, false);
                Block(root, label + " Stain", new Vector3(-1.6f, Range(6f, 9f), side * (z + Range(-1f, 1f))), new Vector3(0.03f, Range(3f, 6f), Range(0.6f, 1.4f)), towerWetStain, false);

                if (random.NextDouble() < 0.5)
                    Block(root, label + " Dead Neon", new Vector3(-1.62f, 12f, side * z), new Vector3(0.06f, 0.18f, 2.6f), towerNeonDead, false);

                for (int r = 0; r < 2; r++)
                {
                    float length = Range(2f, 6f);
                    Block(root, label + " Root", new Vector3(-1.62f, 14f - length * 0.5f, side * (z + Range(-1.5f, 1.5f))), new Vector3(0.1f, length, 0.12f), towerRoots, false);
                }
            }

            Pipe(root, label + " Pipe Low", new Vector3(-1.95f, 2.6f, side * wallCenter), wallLength, 0.32f, towerMetal);
            Pipe(root, label + " Pipe High", new Vector3(-1.9f, 8.3f, side * wallCenter), wallLength, 0.22f, towerRust);
            for (float z = GateOpening + 2.5f; z < HalfWidth - 1f; z += 3f)
            {
                Block(root, label + " Pipe Bracket", new Vector3(-1.75f, 2.6f, side * z), new Vector3(0.5f, 0.8f, 0.15f), towerMetal, false);
                Block(root, label + " Pipe Bracket", new Vector3(-1.72f, 8.3f, side * z), new Vector3(0.4f, 0.6f, 0.12f), towerMetal, false);
            }

            float pillarZ = side * (GateOpening + 0.6f);
            Block(root, label + " Pillar", new Vector3(0f, 9f, pillarZ), new Vector3(4.2f, 18f, 2.6f), towerMegaTrim, true);
            Block(root, label + " Pillar Face", new Vector3(-2.12f, 9f, pillarZ), new Vector3(0.06f, 16f, 2f), towerConcreteDark, false);
            Block(root, label + " Pillar Hazard Low", new Vector3(-2.16f, 1.6f, pillarZ), new Vector3(0.06f, 2f, 2.1f), towerHazard, false);
            Block(root, label + " Pillar Hazard High", new Vector3(-2.16f, 16.2f, pillarZ), new Vector3(0.06f, 1.2f, 2.1f), towerHazard, false);
            Block(root, label + " Pillar Neon", new Vector3(-2.18f, 8.5f, pillarZ + side * 0.7f), new Vector3(0.06f, 11f, 0.18f), neon, false);
            Block(root, label + " Pillar Neon Dead", new Vector3(-2.18f, 8.5f, pillarZ - side * 0.7f), new Vector3(0.06f, 11f, 0.18f), towerNeonDead, false);
            Pipe(root, label + " Pillar Conduit", new Vector3(-2.3f, 8f, pillarZ), 14f, 0.16f, towerRust, true);
            WarningLamp(root, label + " Warning Lamp", new Vector3(-2.3f, 17.3f, pillarZ));
            WarningLamp(root, label + " Low Lamp", new Vector3(-2.3f, 4.2f, side * (GateOpening + 3.2f)));
        }

        Block(root, "Header", new Vector3(0f, 16.6f, 0f), new Vector3(4.4f, 3.2f, GateOpening * 2f + 1.5f), towerMegaPanel, false);
        Block(root, "Header Trim", new Vector3(-2.22f, 15.2f, 0f), new Vector3(0.1f, 0.3f, GateOpening * 2f + 1.5f), towerMegaTrim, false);
        Block(root, "Header Hazard", new Vector3(-2.22f, 15.7f, 0f), new Vector3(0.08f, 0.7f, GateOpening * 2f), towerHazard, false);
        Block(root, "Header Dead Sign", new Vector3(-2.24f, 17.3f, 0f), new Vector3(0.08f, 1.1f, 8f), towerNeonDead, false);
        for (int r = 0; r < 6; r++)
        {
            float length = Range(1.5f, 4f);
            Block(root, "Header Root", new Vector3(-2.26f, 15f - length * 0.5f, Range(-GateOpening, GateOpening)), new Vector3(0.1f, length, 0.12f), towerRoots, false);
        }

        Transform[] doors = new Transform[2];
        Vector3[] offsets = new Vector3[2];
        for (int i = 0; i < 2; i++)
        {
            float side = i == 0 ? -1f : 1f;
            GameObject door = Block(root, (side < 0f ? "South" : "North") + " Door", new Vector3(0f, 6.5f, side * GateOpening * 0.5f), new Vector3(1.5f, 13f, GateOpening), towerMegaPanel, true);
            for (int plate = 0; plate < 3; plate++)
                Block(door.transform, "Door Plate", new Vector3(-0.52f, -0.3f + plate * 0.3f, 0f), new Vector3(0.05f, 0.22f, 0.86f), towerMetal, false);
            Block(door.transform, "Door Chevron", new Vector3(-0.55f, -0.44f, 0f), new Vector3(0.04f, 0.07f, 1f), towerHazard, false);
            Block(door.transform, "Door Chevron High", new Vector3(-0.55f, 0.44f, 0f), new Vector3(0.04f, 0.05f, 1f), towerHazard, false);
            Block(door.transform, "Door Seam", new Vector3(-0.55f, 0f, -side * 0.48f), new Vector3(0.04f, 0.96f, 0.03f), neon, false);
            Block(door.transform, "Door Grime", new Vector3(-0.54f, -0.38f, 0f), new Vector3(0.03f, 0.18f, 1f), towerWetStain, false);
            doors[i] = door.transform;
            offsets[i] = new Vector3(0f, 0f, side * (GateOpening + 0.5f));
        }

        GameObject blocker = AddWall(root, "Gate Blocker", Vector3.zero, new Vector3(1f, 14f, GateOpening * 2f));
        blocker.transform.localPosition = new Vector3(1f, 7f, 0f);

        GameObject growth = new GameObject("Gate Overgrowth");
        growth.transform.SetParent(root, false);
        for (float z = -HalfWidth + 1f; z < HalfWidth - 1f; z += Range(1.2f, 2.2f))
        {
            if (Mathf.Abs(z) < GateOpening + 1.5f)
                continue;

            GameObject tuft = Place(grassTuft, growth.transform, new Vector3(GateX - Range(3f, 4.5f), 0f, z));
            tuft.transform.localScale *= Range(1f, 1.8f);
        }

        BuildTerminal(root, new Vector3(-6f, 0f, -GateOpening - 4.5f));

        GameObject dust = new GameObject("Gate Dust Motes");
        dust.transform.SetParent(root, false);
        dust.transform.localPosition = new Vector3(-8f, 5f, 0f);
        DustMotes motes = dust.AddComponent<DustMotes>();
        motes.AreaSize = new Vector3(16f, 10f, 40f);

        StageGate gate = gateObject.AddComponent<StageGate>();
        gate.EditorSetup(new Transform[0], new[] { blocker }, null);
        gate.EditorSetupDoors(doors, offsets, 6f);
        return gate;
    }

    private static void Pipe(Transform parent, string name, Vector3 localPosition, float length, float radius, Material material, bool vertical = false)
    {
        GameObject pipe = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        pipe.name = name;
        pipe.transform.SetParent(parent, false);
        pipe.transform.localPosition = localPosition;
        pipe.transform.localRotation = vertical ? Quaternion.identity : Quaternion.Euler(90f, 0f, 0f);
        pipe.transform.localScale = new Vector3(radius * 2f, length * 0.5f, radius * 2f);
        pipe.GetComponent<Renderer>().sharedMaterial = material;
        Object.DestroyImmediate(pipe.GetComponent<Collider>());
    }

    private static void BuildTerminal(Transform parent, Vector3 localPosition)
    {
        GameObject terminal = new GameObject("Gate Terminal");
        terminal.transform.SetParent(parent, false);
        terminal.transform.localPosition = localPosition;

        Block(terminal.transform, "Plinth", new Vector3(0f, 0.12f, 0f), new Vector3(1.4f, 0.24f, 1.8f), towerConcreteDark, false);
        Block(terminal.transform, "Console", new Vector3(0f, 0.85f, 0f), new Vector3(0.8f, 1.3f, 1.3f), towerMetal, true);
        Block(terminal.transform, "Console Hood", new Vector3(-0.15f, 1.6f, 0f), new Vector3(1f, 0.15f, 1.4f), towerMegaTrim, false);
        Block(terminal.transform, "Screen", new Vector3(-0.42f, 1.2f, 0f), new Vector3(0.04f, 0.5f, 0.9f), screen, false);
        Block(terminal.transform, "Console Hazard", new Vector3(-0.42f, 0.4f, 0f), new Vector3(0.04f, 0.18f, 1.3f), towerHazard, false);
        Block(terminal.transform, "Console Stain", new Vector3(-0.43f, 0.7f, 0.3f), new Vector3(0.03f, 0.6f, 0.4f), towerWetStain, false);
        Pipe(terminal.transform, "Cable", new Vector3(0.5f, 0.15f, 1.5f), 2.4f, 0.06f, towerRust);
        WarningLamp(terminal.transform, "Terminal Lamp", new Vector3(0f, 1.8f, 0.5f));
    }

    private static void DressOldLine()
    {
        GameObject root = new GameObject("Stage 1 - The Old Line");

        for (int i = 0; i < 7; i++)
        {
            GameObject trap = Place(hedgehog, root.transform, new Vector3(Range(16f, 64f), 0f, Range(-HalfWidth + 8f, HalfWidth - 8f)));
            Retint(trap, charcoal);
            SnapToGround(trap, 0.05f);
        }

        for (int i = 0; i < 3; i++)
        {
            Vector3 center = new Vector3(Range(20f, 60f), 0f, Range(-HalfWidth + 10f, HalfWidth - 10f));
            for (int j = 0; j < 3; j++)
            {
                GameObject drum = Place(barrel, root.transform, center + new Vector3(Range(-1.2f, 1.2f), 0f, Range(-1.2f, 1.2f)));
                Retint(drum, rust);
            }
        }
    }

    private static void DressCommandPost()
    {
        GameObject root = new GameObject("Stage 2 - Command Post");

        Prop(tower, root.transform, new Vector3(110f, 0f, 16f), 200f, 7f, true, rust, 7f);
        Prop(hummer, root.transform, new Vector3(97f, 0f, -14f), 35f, 4.6f, false, mechRust, 4f);
        GameObject crashed = Prop(helicopter, root.transform, new Vector3(130f, 0f, -22f), 70f, 11f, false, mechRust, 7f);
        crashed.transform.rotation = Quaternion.Euler(10f, 70f, 18f);
        SnapToGround(crashed, 0.6f);
        Prop(machineGun, root.transform, new Vector3(104f, 0f, 7f), 260f, 2f, false, rust, 2.5f);
    }

    private static void DressGraveyard()
    {
        GameObject root = new GameObject("Stage 3 - The Graveyard");

        GameObject hull = Prop(tank, root.transform, new Vector3(166f, 0f, 9f), 200f, 7.5f, false, mechRust, 6f);
        float tankScale = hull.transform.localScale.x / tank.transform.localScale.x;

        GameObject turret = Place(tankTower, root.transform, new Vector3(171f, 0f, 15f), 0f);
        turret.transform.localScale *= tankScale;
        turret.transform.rotation = Quaternion.Euler(0f, 35f, 18f);
        Retint(turret, mechRust);
        SnapToGround(turret, 0.3f);

        GameObject barrelGun = Place(tankGun, root.transform, new Vector3(174f, 0f, 18f), 0f);
        barrelGun.transform.localScale *= tankScale;
        barrelGun.transform.rotation = Quaternion.Euler(0f, 110f, 4f);
        Retint(barrelGun, mechRust);
        SnapToGround(barrelGun, 0.1f);

        GameObject tipped = Prop(tank, root.transform, new Vector3(196f, 0f, 26f), 40f, 7.5f, false, mechRust, 6f);
        tipped.transform.rotation = Quaternion.Euler(0f, 40f, 14f);
        SnapToGround(tipped, 0.5f);

        foreach (GameObject part in tankParts)
        {
            GameObject piece = Place(part, root.transform, new Vector3(Range(160f, 205f), 0f, Range(-HalfWidth + 8f, HalfWidth - 8f)));
            piece.transform.localScale *= tankScale;
            Retint(piece, mechRust);
            SnapToGround(piece, 0.1f);
        }

        Vector3[] robotSpots = { new Vector3(179f, 0f, -11f), new Vector3(184f, 0f, 5f), new Vector3(191f, 0f, -26f), new Vector3(207f, 0f, 16f), new Vector3(160f, 0f, -24f) };
        foreach (Vector3 spot in robotSpots)
            Wreck(root.transform, spot);
    }

    private static void Wreck(Transform parent, Vector3 position)
    {
        GameObject wreck = Place(robot, parent, position);
        wreck.name = "Wrecked Robot";

        if (robotPose != null)
            robotPose.SampleAnimation(wreck, robotPose.length * Range(0.1f, 0.6f));

        foreach (Animator animator in wreck.GetComponentsInChildren<Animator>(true))
            Object.DestroyImmediate(animator);

        wreck.transform.rotation = Quaternion.Euler(Range(-8f, 8f), Range(0f, 360f), random.NextDouble() < 0.5 ? Range(78f, 92f) : Range(-92f, -78f));
        Retint(wreck, rust);
        SnapToGround(wreck, 0.25f);

        BoxCollider box = wreck.AddComponent<BoxCollider>();
        Bounds bounds = WorldBounds(wreck);
        box.center = wreck.transform.InverseTransformPoint(bounds.center);
        box.size = new Vector3(1.4f, 1.4f, 1.4f);
        Clear(position.x, position.z, 2.5f);
    }

    private static GameObject Prop(GameObject prefab, Transform parent, Vector3 position, float yaw, float length, bool useHeight, Material material, float clearRadius)
    {
        GameObject prop = Place(prefab, parent, position, yaw);
        Bounds bounds = WorldBounds(prop);
        float current = useHeight ? bounds.size.y : Mathf.Max(bounds.size.x, bounds.size.z);
        if (current > 0.01f)
            prop.transform.localScale *= length / current;

        if (material != null)
            Retint(prop, material);

        SnapToGround(prop, 0.05f);
        Clear(position.x, position.z, clearRadius);
        return prop;
    }

    private static void Retint(GameObject target, Material material)
    {
        foreach (Renderer renderer in target.GetComponentsInChildren<Renderer>(true))
            renderer.sharedMaterials = Enumerable.Repeat(material, renderer.sharedMaterials.Length).ToArray();
    }

    private static void SnapToGround(GameObject target, float sink)
    {
        Bounds bounds = WorldBounds(target);
        target.transform.position += Vector3.up * (-bounds.min.y - sink);
    }

    private static Bounds WorldBounds(GameObject target)
    {
        Renderer[] renderers = target.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0)
            return new Bounds(target.transform.position, Vector3.zero);

        Bounds bounds = renderers[0].bounds;
        foreach (Renderer renderer in renderers)
            bounds.Encapsulate(renderer.bounds);
        return bounds;
    }

    private static void Clear(float x, float z, float radius)
    {
        clearCircles.Add(new Vector4(x, z, radius, 0f));
    }

    private static Material EnvironmentMaterial(string name, Material source, Color color)
    {
        if (!AssetDatabase.IsValidFolder(MaterialFolder))
            AssetDatabase.CreateFolder("Assets/Materials", "Battlefield");

        string path = MaterialFolder + "/" + name + ".mat";
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(source);
            AssetDatabase.CreateAsset(material, path);
        }

        material.CopyPropertiesFromMaterial(source);
        if (material.HasProperty("_Color"))
            material.SetColor("_Color", color);
        if (material.HasProperty("_BaseColor"))
            material.SetColor("_BaseColor", color);
        EditorUtility.SetDirty(material);
        AssetDatabase.SaveAssets();
        return material;
    }

    private static void BuildDawnEnvironment(Scene battlefield)
    {
        clearRects.Add(new Rect(-5f, -10f, 15f, 20f));
        clearRects.Add(new Rect(StageEnds[0] - 4f, -HalfWidth - 5f, 8f, HalfWidth * 2f + 10f));
        clearRects.Add(new Rect(StageEnds[1] - 4f, -HalfWidth - 5f, 8f, HalfWidth * 2f + 10f));
        clearRects.Add(new Rect(GateX - 8f, -HalfWidth - 5f, 60f, HalfWidth * 2f + 10f));
        clearRects.Add(new Rect(GateX - 22f, -14f, 16f, 28f));

        Scene area3 = EditorSceneManager.OpenScene(SourceScene, OpenSceneMode.Additive);
        Scene area2 = EditorSceneManager.OpenScene(Area2Scene, OpenSceneMode.Additive);
        SceneManager.SetActiveScene(battlefield);

        GameObject root = new GameObject("Dawn Environment");
        PlaceGround(area3, root.transform);
        CopySection(area3, root.transform, "Section 1 - Area3 Dawn", new Vector3(37.5f, 0f, 0f), 0f);
        CopySection(area2, root.transform, "Section 2 - Area2 Dawn", new Vector3(112.5f, 0f, 0f), 180f);
        CopySection(area3, root.transform, "Section 3 - Area3 Dawn", new Vector3(182.5f, 0f, 0f), 90f);

        EditorSceneManager.CloseScene(area2, true);
        EditorSceneManager.CloseScene(area3, true);
        SceneManager.SetActiveScene(battlefield);
    }

    private static void PlaceGround(Scene source, Transform parent)
    {
        foreach (GameObject sourceRoot in source.GetRootGameObjects())
        {
            foreach (Renderer renderer in sourceRoot.GetComponentsInChildren<Renderer>())
            {
                if (!renderer.name.StartsWith("Dawn Field"))
                    continue;

                GameObject ground = Object.Instantiate(renderer.gameObject);
                ground.name = "Dawn Field";
                ground.transform.SetParent(parent, false);
                ground.transform.SetPositionAndRotation(renderer.transform.position, renderer.transform.rotation);
                ground.transform.localScale = renderer.transform.lossyScale;
                Bounds bounds = renderer.bounds;
                ground.transform.position += new Vector3(Length * 0.5f - bounds.center.x, 0f, -bounds.center.z);
                StripBehaviours(ground);
                return;
            }
        }

        Debug.LogError("BattlefieldBuilder could not find the Dawn Field ground in " + source.path);
    }

    private static void CopySection(Scene source, Transform parent, string name, Vector3 position, float yaw)
    {
        Vector3 center = SourceCenter(source);

        GameObject section = new GameObject(name);
        section.transform.SetParent(parent, false);
        section.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));

        foreach (GameObject sourceRoot in source.GetRootGameObjects())
        {
            if (SkipSourceRoot(sourceRoot))
                continue;

            GameObject copy = Object.Instantiate(sourceRoot);
            copy.name = sourceRoot.name;
            copy.transform.SetParent(section.transform, false);
            copy.transform.localPosition = sourceRoot.transform.position - new Vector3(center.x, 0f, center.z);
            copy.transform.localRotation = sourceRoot.transform.rotation;
            copy.transform.localScale = sourceRoot.transform.lossyScale;

            foreach (Transform child in copy.GetComponentsInChildren<Transform>(true).ToArray())
            {
                if (child != null && (child.name.StartsWith("Dawn Field") || child.name == "Dawn Post Processing"))
                    Object.DestroyImmediate(child.gameObject);
            }

            StripBehaviours(copy);
            Cull(copy.transform);
        }
    }

    private static bool SkipSourceRoot(GameObject sourceRoot)
    {
        if (SkippedSourceRoots.Contains(sourceRoot.name) || sourceRoot.name.StartsWith("Spawn") || sourceRoot.name.Contains("Exit"))
            return true;

        if (sourceRoot.GetComponentInChildren<PlayerController>(true) != null || sourceRoot.GetComponentInChildren<Camera>(true) != null ||
            sourceRoot.GetComponentInChildren<Health>(true) != null || sourceRoot.GetComponentInChildren<AreaExit>(true) != null ||
            sourceRoot.GetComponentInChildren<AreaSpawn>(true) != null || sourceRoot.GetComponentInChildren<Area3Encounter>(true) != null)
            return true;

        return sourceRoot.GetComponentInChildren<Renderer>(true) == null && sourceRoot.GetComponentInChildren<ParticleSystem>(true) == null;
    }

    private static Vector3 SourceCenter(Scene source)
    {
        Bounds bounds = new Bounds();
        bool found = false;

        foreach (GameObject sourceRoot in source.GetRootGameObjects())
        {
            if (!sourceRoot.name.StartsWith("Dawn Battlefield"))
                continue;

            foreach (Renderer renderer in sourceRoot.GetComponentsInChildren<Renderer>())
            {
                if (renderer.name.StartsWith("Dawn Field") || renderer.bounds.size.x > 120f)
                    continue;

                if (!found)
                {
                    bounds = renderer.bounds;
                    found = true;
                }
                else
                {
                    bounds.Encapsulate(renderer.bounds);
                }
            }
        }

        return found ? bounds.center : Vector3.zero;
    }

    private static void StripBehaviours(GameObject target)
    {
        foreach (MonoBehaviour behaviour in target.GetComponentsInChildren<MonoBehaviour>(true))
        {
            if (behaviour == null)
                continue;

            string typeName = behaviour.GetType().Name;
            bool project = behaviour.GetType().Assembly.GetName().Name == "Assembly-CSharp";
            if (typeName == "PostProcessVolume" || (project && !EnvironmentBehaviours.Contains(typeName)))
                Object.DestroyImmediate(behaviour);
        }
    }

    private static void Cull(Transform target)
    {
        Bounds bounds = WorldBounds(target.gameObject);
        bool small = bounds.size.x < 15f && bounds.size.z < 15f;

        if (small)
        {
            if (bounds.size != Vector3.zero && InClearZone(bounds.center))
                Object.DestroyImmediate(target.gameObject);
            return;
        }

        if (target.childCount == 0 && target.GetComponentInParent<FoliageField>() == null && target.GetComponent<ParticleSystem>() == null && !target.name.StartsWith("Dawn") &&
            target.parent != null && !target.parent.name.StartsWith("Dawn") && (bounds.size.y > 12f || Mathf.Max(bounds.size.x, bounds.size.z) > 40f))
        {
            Object.DestroyImmediate(target.gameObject);
            return;
        }

        foreach (Transform child in target.Cast<Transform>().ToArray())
            Cull(child);
    }

    private static bool InClearZone(Vector3 point)
    {
        foreach (Vector4 circle in clearCircles)
        {
            float dx = point.x - circle.x;
            float dz = point.z - circle.y;
            if (dx * dx + dz * dz < circle.z * circle.z)
                return true;
        }

        foreach (Rect rect in clearRects)
        {
            if (rect.Contains(new Vector2(point.x, point.z)))
                return true;
        }

        return false;
    }

    private static void Verify()
    {
        EditorSceneManager.OpenScene(LevelScene, OpenSceneMode.Single);

        foreach (StageGate gate in Object.FindObjectsByType<StageGate>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            gate.gameObject.SetActive(false);

        PlayerController player = Object.FindAnyObjectByType<PlayerController>(FindObjectsInactive.Include);
        if (player != null)
            player.gameObject.SetActive(false);

        UnityEngine.AI.NavMesh.RemoveAllNavMeshData();
        NavMeshSurface surface = Object.FindAnyObjectByType<NavMeshSurface>();
        surface.BuildNavMesh();

        Vector3 start = new Vector3(6f, 1f, 0f);
        Vector3[] targets =
        {
            new Vector3(70f, 1f, 0f), new Vector3(110f, 1f, 0f), new Vector3(145f, 1f, 0f),
            new Vector3(172f, 1f, -15f), new Vector3(188f, 1f, 17f), new Vector3(200f, 1f, -4f), new Vector3(212f, 1f, 0f),
        };

        foreach (Vector3 target in targets)
        {
            bool fromFound = UnityEngine.AI.NavMesh.SamplePosition(start, out UnityEngine.AI.NavMeshHit from, 3f, UnityEngine.AI.NavMesh.AllAreas);
            bool toFound = UnityEngine.AI.NavMesh.SamplePosition(target, out UnityEngine.AI.NavMeshHit to, 3f, UnityEngine.AI.NavMesh.AllAreas);
            UnityEngine.AI.NavMeshPath path = new UnityEngine.AI.NavMeshPath();
            bool complete = fromFound && toFound && UnityEngine.AI.NavMesh.CalculatePath(from.position, to.position, UnityEngine.AI.NavMesh.AllAreas, path) && path.status == UnityEngine.AI.NavMeshPathStatus.PathComplete;
            Debug.Log($"BATTLEFIELDCHECK to {target} found={toFound} pathComplete={complete}");
        }

        UnityEngine.AI.NavMesh.RemoveAllNavMeshData();
        EditorSceneManager.OpenScene(LevelScene, OpenSceneMode.Single);
    }

    private static RelayPylon[] BuildPylons()
    {
        GameObject root = new GameObject("Relay Pylons");
        Vector3[] spots = { new Vector3(172f, 0f, -18f), new Vector3(188f, 0f, 20f), new Vector3(203f, 0f, -4f) };
        RelayPylon[] pylons = new RelayPylon[spots.Length];

        for (int i = 0; i < spots.Length; i++)
        {
            GameObject pylon = new GameObject("Relay Pylon " + (i + 1));
            pylon.transform.SetParent(root.transform, false);
            pylon.transform.position = spots[i];
            pylon.transform.rotation = Quaternion.Euler(0f, Range(0f, 360f), 0f);

            CapsuleCollider body = pylon.AddComponent<CapsuleCollider>();
            body.center = new Vector3(0f, 2.3f, 0f);
            body.radius = 0.9f;
            body.height = 4.6f;

            Primitive(PrimitiveType.Cylinder, pylon.transform, "Plinth", new Vector3(0f, 0.12f, 0f), new Vector3(2.2f, 0.12f, 2.2f), towerConcreteDark);
            Primitive(PrimitiveType.Cylinder, pylon.transform, "Plinth Hazard", new Vector3(0f, 0.25f, 0f), new Vector3(2.25f, 0.02f, 2.25f), towerHazard);
            Primitive(PrimitiveType.Cylinder, pylon.transform, "Body", new Vector3(0f, 1.65f, 0f), new Vector3(0.9f, 1.4f, 0.9f), towerMetal);

            for (int band = 0; band < 4; band++)
                Primitive(PrimitiveType.Cylinder, pylon.transform, "Rib", new Vector3(0f, 0.7f + band * 0.7f, 0f), new Vector3(1.02f, 0.04f, 1.02f), towerMegaTrim);

            for (int vent = 0; vent < 4; vent++)
            {
                float angle = vent * Mathf.PI * 0.5f;
                Primitive(PrimitiveType.Cube, pylon.transform, "Vent", new Vector3(Mathf.Cos(angle) * 0.46f, 1.7f, Mathf.Sin(angle) * 0.46f), new Vector3(0.05f, 1.6f, 0.22f), towerNeonDead).transform.localRotation = Quaternion.Euler(0f, -angle * Mathf.Rad2Deg, 0f);
                Primitive(PrimitiveType.Cube, pylon.transform, "Root", new Vector3(Mathf.Cos(angle + 0.6f) * 0.47f, 0.9f, Mathf.Sin(angle + 0.6f) * 0.47f), new Vector3(0.07f, Range(0.8f, 1.6f), 0.1f), towerRoots).transform.localRotation = Quaternion.Euler(Range(-10f, 10f), -angle * Mathf.Rad2Deg, Range(-10f, 10f));
            }

            Primitive(PrimitiveType.Cube, pylon.transform, "Wet Stain", new Vector3(0.46f, 1.2f, 0.1f), new Vector3(0.03f, 1.4f, 0.4f), towerWetStain);

            GameObject band2 = Primitive(PrimitiveType.Cylinder, pylon.transform, "Power Band", new Vector3(0f, 3.05f, 0f), new Vector3(0.98f, 0.07f, 0.98f), neon);
            GameObject ring = Primitive(PrimitiveType.Cylinder, pylon.transform, "Spinner", new Vector3(0f, 3.25f, 0f), new Vector3(1.35f, 0.03f, 1.35f), towerRust);
            GameObject core = Primitive(PrimitiveType.Capsule, pylon.transform, "Core", new Vector3(0f, 3.8f, 0f), new Vector3(0.42f, 0.45f, 0.42f), pylonCore);

            for (int bar = 0; bar < 4; bar++)
            {
                float angle = bar * Mathf.PI * 0.5f + Mathf.PI * 0.25f;
                Primitive(PrimitiveType.Cube, pylon.transform, "Cage Bar", new Vector3(Mathf.Cos(angle) * 0.4f, 3.8f, Mathf.Sin(angle) * 0.4f), new Vector3(0.06f, 1.2f, 0.06f), towerMegaTrim);
            }

            Primitive(PrimitiveType.Cylinder, pylon.transform, "Cage Cap", new Vector3(0f, 4.45f, 0f), new Vector3(0.95f, 0.06f, 0.95f), towerMetal);
            Primitive(PrimitiveType.Cylinder, pylon.transform, "Antenna", new Vector3(0.25f, 4.9f, 0f), new Vector3(0.04f, 0.45f, 0.04f), towerRust);

            for (int cable = 0; cable < 3; cable++)
            {
                float angle = cable * Mathf.PI * 2f / 3f;
                GameObject line = Primitive(PrimitiveType.Cylinder, pylon.transform, "Cable", new Vector3(Mathf.Cos(angle) * 1.1f, 0.35f, Mathf.Sin(angle) * 1.1f), new Vector3(0.09f, 0.8f, 0.09f), towerRust);
                line.transform.localRotation = Quaternion.Euler(0f, -angle * Mathf.Rad2Deg, 70f);
            }

            for (int tuft = 0; tuft < 3; tuft++)
            {
                float angle = Range(0f, Mathf.PI * 2f);
                GameObject grassPatch = Place(grassTuft, pylon.transform, spots[i] + new Vector3(Mathf.Cos(angle) * 1.2f, 0f, Mathf.Sin(angle) * 1.2f));
                grassPatch.transform.localScale *= Range(0.9f, 1.4f);
            }

            GameObject lightObject = new GameObject("Core Light");
            lightObject.transform.SetParent(core.transform, false);
            Light glow = lightObject.AddComponent<Light>();
            glow.type = LightType.Point;
            glow.color = new Color(0.35f, 0.95f, 1f);
            glow.intensity = 2.5f;
            glow.range = 6f;

            HackableEnemy hackable = pylon.AddComponent<HackableEnemy>();
            SerializedObject serializedHackable = new SerializedObject(hackable);
            serializedHackable.FindProperty("bodyRenderer").objectReferenceValue = core.GetComponent<Renderer>();
            serializedHackable.ApplyModifiedPropertiesWithoutUndo();

            RelayPylon relay = pylon.AddComponent<RelayPylon>();
            relay.EditorSetup(band2.GetComponent<Renderer>(), glow, towerNeonDead, ring.transform);
            pylons[i] = relay;
            Clear(spots[i].x, spots[i].z, 5f);
        }

        return pylons;
    }

    private static void BuildExit()
    {
        GameObject exit = new GameObject("Exit To Underbelly");
        exit.layer = LayerMask.NameToLayer("Ignore Raycast");
        exit.transform.position = new Vector3(GateX + 2.75f, 2f, 0f);
        BoxCollider trigger = exit.AddComponent<BoxCollider>();
        trigger.isTrigger = true;
        trigger.size = new Vector3(2.5f, 4f, GateOpening * 2f);

        AreaExit areaExit = exit.AddComponent<AreaExit>();
        areaExit.EditorSetup(NextScene, NextSpawnId, FallbackScene);

        GameObject courtyard = new GameObject("Beyond The Gate");
        Block(courtyard.transform, "Descent Plate", new Vector3(GateX + 18f, 0.02f, 0f), new Vector3(10f, 0.04f, 12f), panel, false);
        Block(courtyard.transform, "Descent Hazard", new Vector3(GateX + 13f, 0.05f, 0f), new Vector3(0.6f, 0.04f, 12f), hazard, false);
        WarningLamp(courtyard.transform, "Descent Lamp South", new Vector3(GateX + 18f, 0.3f, -6.5f));
        WarningLamp(courtyard.transform, "Descent Lamp North", new Vector3(GateX + 18f, 0.3f, 6.5f));
        AddWall(courtyard.transform, "Courtyard South", new Vector3(GateX + 12.5f, WallHeight * 0.5f, -GateOpening - 1f), new Vector3(25f, WallHeight, 1f));
        AddWall(courtyard.transform, "Courtyard North", new Vector3(GateX + 12.5f, WallHeight * 0.5f, GateOpening + 1f), new Vector3(25f, WallHeight, 1f));
    }

    [MenuItem("Tools/Late Bloomers/Apply Battlefield Waves")]
    public static void ApplyWavesToScene()
    {
        if (!LoadAssets())
            return;

        Scene scene = EditorSceneManager.OpenScene(LevelScene, OpenSceneMode.Single);
        StageDirector[] directors = Object.FindObjectsByType<StageDirector>(FindObjectsInactive.Include, FindObjectsSortMode.None);

        for (int index = 0; index < Stages.Length; index++)
        {
            StageDirector stage = directors.FirstOrDefault(d => d.name == "Stage " + (index + 1));
            if (stage == null)
                continue;

            SerializedObject serialized = new SerializedObject(stage);
            StageGate entry = serialized.FindProperty("entryGate").objectReferenceValue as StageGate;
            StageGate exit = serialized.FindProperty("exitGate").objectReferenceValue as StageGate;
            Transform respawn = serialized.FindProperty("respawnPoint").objectReferenceValue as Transform;
            stage.EditorSetup(Stages[index].Title, Stages[index].Description, Stages[index].Waves(StageStarts[index]), entry, exit, respawn);

            if (index == Stages.Length - 1)
                SlowReinforcements(stage);

            EditorUtility.SetDirty(stage);
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Verify();
        Debug.Log("Battlefield waves applied to " + LevelScene);
    }

    private static void SlowReinforcements(StageDirector stage)
    {
        SerializedObject serialized = new SerializedObject(stage);
        serialized.FindProperty("reinforcementDelay").floatValue = 10f;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    [MenuItem("Tools/Late Bloomers/Apply Battlefield Dressing")]
    public static void ApplyDressingToScene()
    {
        if (!LoadAssets())
            return;

        Scene scene = EditorSceneManager.OpenScene(LevelScene, OpenSceneMode.Single);
        Dress();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Verify();
        Debug.Log("Battlefield dressing applied to " + LevelScene);
    }

    private static void Dress()
    {
        random = new System.Random(1916);

        GameObject previous = GameObject.Find("Final Dressing");
        if (previous != null)
            Object.DestroyImmediate(previous);

        Material dawnMud = Load<Material>("Assets/Materials/Level1Dawn/DawnMud.mat");
        Material dawnPuddle = Load<Material>("Assets/Materials/TestSceneTower/TowerPuddleWater.mat");
        Material dawnSandbag = Load<Material>("Assets/Materials/Level1Dawn/DawnSandbag.mat");
        Material dawnWire = Load<Material>("Assets/Materials/Level1Dawn/DawnWire.mat");
        Material dawnWood = Load<Material>("Assets/Materials/Level1Dawn/DawnWood.mat");
        Material dawnCrate = Load<Material>("Assets/Materials/Level1Dawn/DawnCrate.mat");
        Material dawnScorch = Load<Material>("Assets/Materials/Level1Dawn/DawnScorch.mat");
        Material dawnFoliage = Load<Material>("Assets/Materials/Level1Dawn/DawnField.mat");
        GameObject pine = Load<GameObject>("Assets/Prefab/Environment/PT_Pine_Tree_03_green.prefab");
        GameObject poppy = Load<GameObject>("Assets/Prefab/Environment/PT_Poppy_02.prefab");
        GameObject[] thinTrees =
        {
            Load<GameObject>("Assets/ImportedAssets/LowPolyTreePack/Prefabs/Tree Type1 01.prefab"),
            Load<GameObject>("Assets/ImportedAssets/LowPolyTreePack/Prefabs/Tree Type1 03.prefab"),
            Load<GameObject>("Assets/ImportedAssets/LowPolyTreePack/Prefabs/Tree Type3 02.prefab"),
        };

        GameObject root = new GameObject("Final Dressing");

        RegisterClearZones();
        ClearPathAndCameraBand();
        BuildWornTrack(root.transform, dawnMud);
        BuildBunkers(root.transform);
        BuildCraters(root.transform, dawnMud, dawnPuddle, dawnFoliage);
        BuildTrenches(root.transform, dawnMud, dawnSandbag, dawnWire, dawnWood);
        BuildRelics(root.transform, dawnCrate, poppy);
        BuildEdgeStands(root.transform, pine, thinTrees);
        BuildTechTrail(root.transform, dawnScorch);
        BuildAtmosphere(root.transform);
        BrightenGate();
    }

    private static void RegisterClearZones()
    {
        clearCircles.Clear();
        clearRects.Clear();
        clearRects.Add(new Rect(-5f, -10f, 15f, 20f));
        clearRects.Add(new Rect(StageEnds[0] - 4f, -HalfWidth - 5f, 8f, HalfWidth * 2f + 10f));
        clearRects.Add(new Rect(StageEnds[1] - 4f, -HalfWidth - 5f, 8f, HalfWidth * 2f + 10f));
        clearRects.Add(new Rect(GateX - 8f, -HalfWidth - 5f, 60f, HalfWidth * 2f + 10f));

        Vector4[] props =
        {
            new Vector4(110f, 16f, 7f), new Vector4(97f, -14f, 4f), new Vector4(130f, -22f, 7f), new Vector4(104f, 7f, 2.5f),
            new Vector4(166f, 9f, 6f), new Vector4(196f, 26f, 6f), new Vector4(171f, 15f, 3f), new Vector4(174f, 18f, 3f),
            new Vector4(172f, -18f, 5f), new Vector4(188f, 20f, 5f), new Vector4(203f, -4f, 5f),
            new Vector4(179f, -11f, 2.5f), new Vector4(184f, 5f, 2.5f), new Vector4(191f, -26f, 2.5f), new Vector4(207f, 16f, 2.5f), new Vector4(160f, -24f, 2.5f),
        };

        foreach (Vector4 prop in props)
            Clear(prop.x, prop.y, prop.z);
    }

    internal static float TrackZ(float x)
    {
        float settle = Mathf.Clamp01((GateX - 12f - x) / 30f);
        return (4.5f * Mathf.Sin(x * 0.045f) + 1.5f * Mathf.Sin(x * 0.11f + 1f)) * settle;
    }

    private static void ClearPathAndCameraBand()
    {
        foreach (Transform tree in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
        {
            if (tree == null || !IsTree(tree))
                continue;

            Vector3 p = tree.position;
            if (p.x < 6f || p.x > GateX - 2f)
                continue;

            float offset = p.z - TrackZ(p.x);
            if (offset > -8f && offset < 3f)
                Object.DestroyImmediate(tree.gameObject);
        }
    }

    private static bool IsTree(Transform t)
    {
        if (t.parent != null && IsTree(t.parent))
            return false;

        string name = t.name;
        bool tree = name.StartsWith("PT_Fruit_Tree") || name.StartsWith("PT_Pine_Tree") || name.StartsWith("Tree Type") ||
            name.StartsWith("rock_lg") || name.StartsWith("PT_Menhir_Rock") || (name.ToLowerInvariant().Contains("rock") && !name.Contains("Pile"));
        if (!tree || name.Contains("stump") || name.Contains("logs") || name.Contains("LOD"))
            return false;

        Transform ancestor = t.parent;
        while (ancestor != null)
        {
            if (ancestor.name.StartsWith("Gate ") || ancestor.name == "Entry - Burned Gap" || ancestor.name == "Final Dressing")
                return false;
            ancestor = ancestor.parent;
        }

        return true;
    }

    private static void BuildWornTrack(Transform parent, Material mud)
    {
        GameObject track = new GameObject("Worn Track");
        track.transform.SetParent(parent, false);

        for (float x = 5f; x < GateX - 3f; x += 1.6f)
        {
            float width = Mathf.Lerp(2.6f, 4.2f, Mathf.InverseLerp(5f, GateX, x));
            Flat(track.transform, "Track", new Vector3(x + Range(-0.4f, 0.4f), 0.012f + Range(0f, 0.004f), TrackZ(x) + Range(-0.5f, 0.5f)), new Vector2(Range(3f, 4f), width * Range(0.8f, 1.05f)), Range(0f, 360f), mud);
        }
    }

    private static void BuildCraters(Transform parent, Material mud, Material puddle, Material moss)
    {
        GameObject craters = new GameObject("Shell Craters");
        craters.transform.SetParent(parent, false);

        for (int i = 0; i < 46; i++)
        {
            float x = Range(10f, GateX - 10f);
            float z = Range(-HalfWidth + 6f, HalfWidth - 6f);
            if (Mathf.Abs(z - TrackZ(x)) < 4f || InClearZone(new Vector3(x, 0f, z)))
                continue;

            float radius = Range(1.6f, 3.4f) * Mathf.Lerp(0.8f, 1.3f, x / GateX);
            GameObject crater = new GameObject("Crater");
            crater.transform.SetParent(craters.transform, false);
            crater.transform.position = new Vector3(x, 0f, z);

            GameObject rim = Primitive(PrimitiveType.Sphere, crater.transform, "Grassy Rim", new Vector3(0f, -radius * 0.08f, 0f), new Vector3(radius * 2.3f, radius * 0.32f, radius * 2.1f), moss);
            rim.transform.localRotation = Quaternion.Euler(0f, Range(0f, 360f), 0f);
            Flat(crater.transform, "Crater Floor", new Vector3(0f, 0.03f, 0f), new Vector2(radius * 1.5f, radius * 1.35f), Range(0f, 360f), mud).transform.localPosition = new Vector3(0f, radius * 0.05f + 0.02f, 0f);

            if (random.NextDouble() < 0.4)
                Flat(crater.transform, "Still Water", crater.transform.position + new Vector3(0f, radius * 0.05f + 0.04f, 0f), new Vector2(radius * 0.9f, radius * 0.75f), Range(0f, 360f), puddle);

            for (int t = 0; t < 4; t++)
            {
                float angle = Range(0f, Mathf.PI * 2f);
                GameObject tuft = Place(grassTuft, crater.transform, crater.transform.position + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * radius * Range(0.9f, 1.2f));
                tuft.transform.localScale *= Range(1.1f, 1.8f);
            }
        }
    }

    private static void BuildTrenches(Transform parent, Material mud, Material sandbag, Material wire, Material wood)
    {
        GameObject trenches = new GameObject("Overgrown Trenches");
        trenches.transform.SetParent(parent, false);

        Vector4[] lines =
        {
            new Vector4(18f, -26f, 40f, -10f), new Vector4(22f, 24f, 48f, 12f), new Vector4(44f, -28f, 66f, -16f),
            new Vector4(84f, 26f, 112f, 20f), new Vector4(90f, -24f, 122f, -12f), new Vector4(136f, 28f, 146f, 14f),
            new Vector4(156f, -28f, 196f, -14f), new Vector4(160f, 26f, 200f, 12f),
        };

        foreach (Vector4 line in lines)
        {
            Vector3 start = new Vector3(line.x, 0f, line.y);
            Vector3 end = new Vector3(line.z, 0f, line.w);
            Vector3 direction = (end - start).normalized;
            float length = Vector3.Distance(start, end);
            float yaw = Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg;

            for (float d = 0f; d < length; d += 2.4f)
            {
                Vector3 point = start + direction * d + new Vector3(Range(-0.4f, 0.4f), 0f, Range(-0.4f, 0.4f));
                if (InClearZone(point))
                    continue;

                Flat(trenches.transform, "Trench Ditch", point + Vector3.up * 0.015f, new Vector2(1.8f, 3f), yaw + Range(-6f, 6f), mud);

                if (random.NextDouble() < 0.65)
                {
                    GameObject bag = Primitive(PrimitiveType.Cube, trenches.transform, "Slumped Sandbags", point + direction * 0.4f + Quaternion.Euler(0f, 90f, 0f) * direction * 1.1f + Vector3.up * 0.12f, new Vector3(Range(0.9f, 1.6f), Range(0.25f, 0.45f), 0.6f), sandbag);
                    bag.transform.rotation = Quaternion.Euler(Range(-12f, 12f), yaw + 90f + Range(-15f, 15f), Range(-14f, 14f));
                }

                if (random.NextDouble() < 0.5)
                {
                    Vector3 side = Quaternion.Euler(0f, -90f, 0f) * direction * 1.6f;
                    WirePicket(trenches.transform, point + side, yaw, wire, wood);
                }

                GameObject tuft = Place(grassTuft, trenches.transform, point + new Vector3(Range(-1f, 1f), 0f, Range(-1f, 1f)));
                tuft.transform.localScale *= Range(1.2f, 2f);
            }
        }
    }

    private static void WirePicket(Transform parent, Vector3 position, float yaw, Material wire, Material wood)
    {
        GameObject picket = new GameObject("Wire Picket");
        picket.transform.SetParent(parent, false);
        picket.transform.position = position;
        picket.transform.rotation = Quaternion.Euler(Range(-25f, 25f), yaw + Range(-20f, 20f), Range(-30f, 30f));

        Primitive(PrimitiveType.Cylinder, picket.transform, "Post", new Vector3(0f, 0.55f, 0f), new Vector3(0.07f, 0.6f, 0.07f), random.NextDouble() < 0.5 ? towerRust : wood);
        for (int s = 0; s < 3; s++)
        {
            GameObject strand = Primitive(PrimitiveType.Cube, picket.transform, "Wire", new Vector3(0f, 0.35f + s * 0.28f, 1f), new Vector3(0.02f, 0.02f, 2f), wire);
            strand.transform.localRotation = Quaternion.Euler(Range(-8f, 8f), Range(-6f, 6f), 0f);
        }
    }

    private static void BuildRelics(Transform parent, Material crateMaterial, GameObject poppy)
    {
        GameObject relics = new GameObject("Forgotten Relics");
        relics.transform.SetParent(parent, false);

        for (int i = 0; i < 70; i++)
        {
            float x = Range(12f, GateX - 6f);
            float z = Range(-HalfWidth + 5f, HalfWidth - 5f);
            Vector3 point = new Vector3(x, 0f, z);
            if (InClearZone(point))
                continue;

            double roll = random.NextDouble();
            if (roll < 0.45)
            {
                GameObject helmet = Primitive(PrimitiveType.Sphere, relics.transform, "Rusted Helmet", point + Vector3.up * 0.02f, new Vector3(0.34f, 0.16f, 0.38f), towerRust);
                helmet.transform.rotation = Quaternion.Euler(Range(-25f, 25f), Range(0f, 360f), Range(-25f, 25f));
                Primitive(PrimitiveType.Cylinder, helmet.transform, "Brim", new Vector3(0f, -0.3f, 0f), new Vector3(1.25f, 0.06f, 1.2f), towerRust);
            }
            else if (roll < 0.65)
            {
                GameObject box = Primitive(PrimitiveType.Cube, relics.transform, "Rotting Crate", point + Vector3.up * 0.2f, new Vector3(Range(0.6f, 1f), Range(0.35f, 0.55f), Range(0.5f, 0.8f)), crateMaterial);
                box.transform.rotation = Quaternion.Euler(Range(-10f, 10f), Range(0f, 360f), Range(-18f, 18f));
            }

            for (int p = 0; p < 3; p++)
            {
                GameObject flower = Place(poppy, relics.transform, point + new Vector3(Range(-1.5f, 1.5f), 0f, Range(-1.5f, 1.5f)));
                flower.transform.localScale *= Range(0.9f, 1.4f);
            }
        }
    }

    private static void BuildBunkers(Transform parent)
    {
        GameObject bunkers = new GameObject("Broken Pillboxes");
        bunkers.transform.SetParent(parent, false);

        Vector3[] spots = { new Vector3(118f, 0f, -26f), new Vector3(92f, 0f, 24f), new Vector3(178f, 0f, 27f), new Vector3(158f, 0f, -26f), new Vector3(197f, 0f, -24f) };
        foreach (Vector3 spot in spots)
        {
            GameObject bunker = new GameObject("Pillbox");
            bunker.transform.SetParent(bunkers.transform, false);
            bunker.transform.position = spot;
            bunker.transform.rotation = Quaternion.Euler(0f, Range(0f, 360f), 0f);

            GameObject shell = Block(bunker.transform, "Shell", new Vector3(0f, 0.9f, 0f), new Vector3(4.2f, 1.8f, 3.4f), towerConcrete, true);
            shell.transform.localRotation = Quaternion.Euler(Range(-4f, 4f), 0f, Range(-6f, 6f));
            Block(bunker.transform, "Roof", new Vector3(0.3f, 1.95f, 0.2f), new Vector3(4.6f, 0.4f, 3.8f), towerConcreteDark, false).transform.localRotation = Quaternion.Euler(Range(-8f, 8f), Range(-5f, 5f), Range(-10f, 10f));
            Block(bunker.transform, "Firing Slit", new Vector3(0f, 1.3f, -1.72f), new Vector3(2.2f, 0.28f, 0.06f), towerNeonDead, false);
            Block(bunker.transform, "Moss Cap", new Vector3(0.2f, 2.2f, 0.1f), new Vector3(3.8f, 0.12f, 3.1f), towerSlime, false);
            Block(bunker.transform, "Rubble", new Vector3(2.6f, 0.25f, 0.8f), new Vector3(1.3f, 0.5f, 1.1f), towerConcrete, false).transform.localRotation = Quaternion.Euler(Range(0f, 30f), Range(0f, 360f), Range(0f, 30f));
            Block(bunker.transform, "Rubble", new Vector3(-2.4f, 0.2f, -0.9f), new Vector3(0.9f, 0.4f, 0.8f), towerConcreteDark, false).transform.localRotation = Quaternion.Euler(Range(0f, 30f), Range(0f, 360f), Range(0f, 30f));

            for (int r = 0; r < 5; r++)
            {
                float length = Range(0.6f, 1.6f);
                Block(bunker.transform, "Root", new Vector3(Range(-2f, 2f), 2.2f - length * 0.5f, -1.75f), new Vector3(0.08f, length, 0.06f), towerRoots, false);
            }

            for (int t = 0; t < 6; t++)
            {
                GameObject tuft = Place(grassTuft, bunker.transform, spot + new Vector3(Range(-3f, 3f), 0f, Range(-2.6f, 2.6f)));
                tuft.transform.localScale *= Range(1.3f, 2.2f);
            }

            Clear(spot.x, spot.z, 3.5f);
        }
    }

    private static void BuildEdgeStands(Transform parent, GameObject pine, GameObject[] thinTrees)
    {
        GameObject stands = new GameObject("Edge Stands");
        stands.transform.SetParent(parent, false);

        foreach (float side in new[] { -1f, 1f })
        {
            for (float x = 4f; x < GateX + 2f; x += Range(2.4f, 3.6f))
            {
                float z = side * (HalfWidth - Range(0.5f, 2.5f));
                GameObject prefab = random.NextDouble() < 0.55 ? pine : thinTrees[random.Next(thinTrees.Length)];
                if (prefab == null)
                    continue;

                GameObject tree = Place(prefab, stands.transform, new Vector3(x, 0f, z));
                tree.transform.localScale = Vector3.Scale(tree.transform.localScale, new Vector3(Range(0.65f, 0.85f), Range(0.95f, 1.35f), Range(0.65f, 0.85f)));

                GameObject brush = Place(grassTuft, stands.transform, new Vector3(x + Range(-1f, 1f), 0f, z - side * Range(1f, 3f)));
                brush.transform.localScale *= Range(2f, 3.2f);
            }
        }

        for (float z = -HalfWidth + 2f; z < HalfWidth - 1f; z += Range(2f, 3f))
        {
            if (Mathf.Abs(z) < 9f)
                continue;

            GameObject tree = Place(pine, stands.transform, new Vector3(Range(1f, 3f), 0f, z));
            tree.transform.localScale = Vector3.Scale(tree.transform.localScale, new Vector3(0.75f, Range(1f, 1.3f), 0.75f));
        }
    }

    private static void BuildTechTrail(Transform parent, Material scorch)
    {
        GameObject trail = new GameObject("Tech Trail");
        trail.transform.SetParent(parent, false);

        float[] cableStarts = { 104f, 140f, 152f, 160f, 172f };
        float[] cableOffsets = { -6f, 7f, -10f, 11f, -3f };
        for (int c = 0; c < cableStarts.Length; c++)
        {
            Vector3 previous = new Vector3(cableStarts[c], 0.05f, TrackZ(cableStarts[c]) + cableOffsets[c]);
            for (float x = cableStarts[c] + 1.5f; x <= GateX - 2.5f; x += 1.5f)
            {
                float t = Mathf.InverseLerp(cableStarts[c], GateX - 2.5f, x);
                float lateral = Mathf.Lerp(cableOffsets[c], cableOffsets[c] * 0.25f, t * t) + Mathf.Sin(x * 0.4f + c) * 0.3f;
                Vector3 point = new Vector3(x, 0.05f, TrackZ(x) + lateral);
                CableSegment(trail.transform, previous, point, c == 0 ? towerNeonDead : towerRust);
                previous = point;
            }
        }

        for (float x = 168f; x < GateX - 3f; x += Range(5f, 7f))
            Flat(trail.transform, "Scorch", new Vector3(x, 0.02f, TrackZ(x) + Range(-9f, 9f)), new Vector2(Range(2f, 3.5f), Range(1.6f, 3f)), Range(0f, 360f), scorch);

        int lampIndex = 0;
        for (float x = 150f; x < GateX - 4f; x += Mathf.Lerp(12f, 5f, Mathf.InverseLerp(150f, GateX, x)))
        {
            foreach (float side in new[] { -1f, 1f })
            {
                Vector3 basePoint = new Vector3(x, 0f, TrackZ(x) + side * Range(4.5f, 6f));
                if (InClearZone(basePoint) && x < GateX - 22f)
                    continue;

                GameObject post = new GameObject("Dead Lamp Post");
                post.transform.SetParent(trail.transform, false);
                post.transform.position = basePoint;
                post.transform.rotation = Quaternion.Euler(Range(-6f, 6f), Range(0f, 360f), Range(-6f, 6f));
                Primitive(PrimitiveType.Cylinder, post.transform, "Pole", new Vector3(0f, 1.2f, 0f), new Vector3(0.12f, 1.2f, 0.12f), towerMetal);
                Primitive(PrimitiveType.Cube, post.transform, "Head", new Vector3(0f, 2.45f, 0f), new Vector3(0.3f, 0.18f, 0.3f), towerMegaTrim);

                float progress = Mathf.InverseLerp(170f, GateX - 4f, x);
                if (progress > 0.35f && (lampIndex++ % 2 == 0 || progress > 0.75f))
                {
                    Transform lamp = Block(post.transform, "Lamp", new Vector3(0f, 2.3f, 0f), new Vector3(0.2f, 0.12f, 0.2f), warningLamp, false).transform;
                    FlickerLamp flicker = lamp.gameObject.AddComponent<FlickerLamp>();
                    flicker.TargetRenderer = lamp.GetComponent<Renderer>();
                    flicker.EmissionColor = new Color(3f, 0.4f, 0.1f) * Mathf.Lerp(0.5f, 1.2f, progress);
                    flicker.Period = Range(1.4f, 2.6f);
                    Light glow = new GameObject("Lamp Light").AddComponent<Light>();
                    glow.transform.SetParent(lamp, false);
                    glow.type = LightType.Point;
                    glow.color = new Color(1f, 0.35f, 0.12f);
                    glow.intensity = Mathf.Lerp(0.6f, 2f, progress);
                    glow.range = Mathf.Lerp(3f, 6f, progress);
                }
                else
                {
                    Block(post.transform, "Dead Bulb", new Vector3(0f, 2.3f, 0f), new Vector3(0.2f, 0.12f, 0.2f), towerNeonDead, false);
                }
            }
        }

        for (float x = GateX - 14f; x < GateX - 2.5f; x += 1.6f)
        {
            foreach (float side in new[] { -1f, 1f })
                Block(trail.transform, "Guide Strip", new Vector3(x, 0.03f, side * 3.4f), new Vector3(0.9f, 0.03f, 0.14f), neon, false);
        }
    }

    private static void CableSegment(Transform parent, Vector3 from, Vector3 to, Material material)
    {
        Vector3 middle = (from + to) * 0.5f;
        float length = Vector3.Distance(from, to);
        GameObject cable = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        cable.name = "Cable";
        cable.transform.SetParent(parent, false);
        cable.transform.position = middle;
        cable.transform.rotation = Quaternion.LookRotation(to - from) * Quaternion.Euler(90f, 0f, 0f);
        cable.transform.localScale = new Vector3(0.11f, length * 0.52f, 0.11f);
        cable.GetComponent<Renderer>().sharedMaterial = material;
        Object.DestroyImmediate(cable.GetComponent<Collider>());
    }

    private static void BuildAtmosphere(Transform parent)
    {
        GameObject air = new GameObject("Drifting Pollen");
        air.transform.SetParent(parent, false);

        for (float x = 20f; x < GateX; x += 40f)
        {
            GameObject cloud = new GameObject("Pollen");
            cloud.transform.SetParent(air.transform, false);
            cloud.transform.position = new Vector3(x, 2f, TrackZ(x));
            DustMotes motes = cloud.AddComponent<DustMotes>();
            motes.AreaSize = new Vector3(40f, 4f, 60f);
            motes.MaxParticles = 220;
            float warmth = Mathf.InverseLerp(20f, GateX, x);
            motes.Color = Color.Lerp(new Color(1f, 0.95f, 0.75f, 0.55f), new Color(1f, 0.7f, 0.5f, 0.45f), warmth);
        }

        GameObject glow = new GameObject("Gate Glow");
        glow.transform.SetParent(parent, false);
        glow.transform.position = new Vector3(GateX - 3f, 6f, 0f);
        glow.transform.rotation = Quaternion.Euler(18f, -90f, 0f);
        Light spot = glow.AddComponent<Light>();
        spot.type = LightType.Spot;
        spot.color = new Color(1f, 0.38f, 0.15f);
        spot.intensity = 3.5f;
        spot.range = 40f;
        spot.spotAngle = 70f;

        GameObject fill = new GameObject("Gate Fill");
        fill.transform.SetParent(parent, false);
        fill.transform.position = new Vector3(GateX - 6f, 3f, 0f);
        Light point = fill.AddComponent<Light>();
        point.type = LightType.Point;
        point.color = new Color(0.4f, 0.95f, 1f);
        point.intensity = 1.6f;
        point.range = 14f;
    }

    private static void BrightenGate()
    {
        GameObject gate = GameObject.Find("Blast Gate");
        if (gate == null)
            return;

        foreach (Light lamp in gate.GetComponentsInChildren<Light>(true))
        {
            lamp.intensity = Mathf.Max(lamp.intensity, 3.5f);
            lamp.range = Mathf.Max(lamp.range, 9f);
        }
    }

    private static GameObject Flat(Transform parent, string name, Vector3 position, Vector2 size, float yaw, Material material)
    {
        GameObject flat = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        flat.name = name;
        flat.transform.SetParent(parent, false);
        flat.transform.position = position;
        flat.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        flat.transform.localScale = new Vector3(size.x, 0.004f, size.y);
        flat.GetComponent<Renderer>().sharedMaterial = material;
        Object.DestroyImmediate(flat.GetComponent<Collider>());
        return flat;
    }

    private static StageDirector BuildStage(int index, float playerHeight, StageGate entry, StageGate exit)
    {
        float xStart = StageStarts[index];
        float xEnd = StageEnds[index];

        GameObject stageObject = new GameObject("Stage " + (index + 1));
        stageObject.layer = LayerMask.NameToLayer("Ignore Raycast");

        BoxCollider trigger = stageObject.AddComponent<BoxCollider>();
        trigger.isTrigger = true;
        float triggerStart = xStart + 8f;
        float triggerEnd = xEnd - 2f;
        trigger.center = new Vector3((triggerStart + triggerEnd) * 0.5f, 2f, 0f);
        trigger.size = new Vector3(triggerEnd - triggerStart, 4f, HalfWidth * 2f);

        GameObject respawn = new GameObject("Respawn Point");
        respawn.transform.SetParent(stageObject.transform, false);
        respawn.transform.SetPositionAndRotation(new Vector3(xStart + 6f, playerHeight, 0f), Quaternion.Euler(0f, 90f, 0f));

        StageDirector stage = stageObject.AddComponent<StageDirector>();
        StageInfo info = Stages[index];
        stage.EditorSetup(info.Title, info.Description, info.Waves(xStart), entry, exit, respawn.transform);
        return stage;
    }

    private static GameObject Place(GameObject prefab, Transform parent, Vector3 position)
    {
        return Place(prefab, parent, position, Range(0f, 360f));
    }

    private static GameObject Place(GameObject prefab, Transform parent, Vector3 position, float yaw)
    {
        GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        instance.transform.position = position;
        instance.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        return instance;
    }

    private static GameObject Block(Transform parent, string name, Vector3 localPosition, Vector3 size, Material material, bool solid)
    {
        GameObject block = GameObject.CreatePrimitive(PrimitiveType.Cube);
        block.name = name;
        block.transform.SetParent(parent, false);
        block.transform.localPosition = localPosition;
        block.transform.localScale = size;
        block.GetComponent<Renderer>().sharedMaterial = material;

        if (!solid)
            Object.DestroyImmediate(block.GetComponent<Collider>());

        return block;
    }

    private static GameObject Primitive(PrimitiveType type, Transform parent, string name, Vector3 localPosition, Vector3 scale, Material material)
    {
        GameObject shape = GameObject.CreatePrimitive(type);
        shape.name = name;
        shape.transform.SetParent(parent, false);
        shape.transform.localPosition = localPosition;
        shape.transform.localScale = scale;
        shape.GetComponent<Renderer>().sharedMaterial = material;
        Object.DestroyImmediate(shape.GetComponent<Collider>());
        return shape;
    }

    private static void WarningLamp(Transform parent, string name, Vector3 localPosition)
    {
        GameObject lamp = Block(parent, name, localPosition, new Vector3(0.35f, 0.35f, 0.35f), warningLamp, false);

        FlickerLamp flicker = lamp.AddComponent<FlickerLamp>();
        flicker.TargetRenderer = lamp.GetComponent<Renderer>();
        flicker.EmissionColor = new Color(3f, 0.35f, 0.1f);
        flicker.Period = Range(1.1f, 2.2f);

        GameObject lightObject = new GameObject("Lamp Light");
        lightObject.transform.SetParent(lamp.transform, false);
        Light glow = lightObject.AddComponent<Light>();
        glow.type = LightType.Point;
        glow.color = new Color(1f, 0.3f, 0.12f);
        glow.intensity = 2f;
        glow.range = 6f;
    }

    private static float Range(float min, float max)
    {
        return min + (float)random.NextDouble() * (max - min);
    }

    private static void PointArea3AtBattlefield()
    {
        Scene area3 = EditorSceneManager.OpenScene(SourceScene, OpenSceneMode.Single);

        foreach (GameObject root in area3.GetRootGameObjects())
        {
            Area3Encounter encounter = root.GetComponentInChildren<Area3Encounter>(true);
            if (encounter == null)
                continue;

            SerializedObject serialized = new SerializedObject(encounter);
            serialized.FindProperty("nextScene").stringValue = BattlefieldSplitter.First;
            serialized.FindProperty("nextSpawnId").stringValue = EntrySpawnId;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        EditorSceneManager.MarkSceneDirty(area3);
        EditorSceneManager.SaveScene(area3);
    }

    private static void AddToBuildSettings()
    {
        List<EditorBuildSettingsScene> scenes = EditorBuildSettings.scenes.ToList();
        scenes.RemoveAll(s => s.path == LevelScene);
        scenes.Add(new EditorBuildSettingsScene(LevelScene, false));
        EditorBuildSettings.scenes = scenes.ToArray();
        AssetDatabase.SaveAssets();
    }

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
            Title = "Stage 1 - The Old Line",
            Description = "Machines still man the trenches. Close in on the gunners behind the barricades.",
            Waves = x => new[]
            {
                Wave(0, 2f, x, M(30, -8), M(30, 8), M(38, 0), R(54, -6), R(54, 10)),
                Wave(0, 4f, x, M(20, -20), M(20, 20), M(45, -18), M(45, 18), R(60, 0), R(62, -16)),
            },
        },
        new StageInfo
        {
            Title = "Stage 2 - Command Post",
            Description = "The post still runs on its last orders. Hack the controllers before their fields land.",
            Waves = x => new[]
            {
                Wave(0, 2f, x, M(25, 0), M(28, -12), C(40, 6), R(50, 20)),
                Wave(0, 4f, x, M(20, -18), M(20, 18), M(35, 0), C(55, -10), R(62, 0)),
            },
        },
        new StageInfo
        {
            Title = "Stage 3 - The Graveyard",
            Description = "Three relays keep the gate sealed. Hack every relay while its guardians close in.",
            Waves = x => new[]
            {
                Wave(0, 2f, x, M(20, -10), M(20, 10), C(35, 0), R(42, 22)),
                Wave(0, 4f, x, M(12, -24), M(12, 24), M(48, -14), M(48, 14)),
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

    private static Spot[] Ring(float x, float z, float radius, int count)
    {
        Spot[] spots = new Spot[count];
        for (int i = 0; i < count; i++)
        {
            float angle = i * Mathf.PI * 2f / count;
            spots[i] = M(x + Mathf.Cos(angle) * radius, z + Mathf.Sin(angle) * radius);
        }
        return spots;
    }

    private static StageWave Wave(int startWhenRemaining, float delay, float xStart, params Spot[] spots)
    {
        return new StageWave
        {
            startWhenRemaining = startWhenRemaining,
            delay = delay,
            spawns = spots
                .Select(s => new EnemySpawn(s.Prefab, new Vector3(xStart + s.X, EnemyHeight, s.Z)))
                .ToArray(),
        };
    }
}

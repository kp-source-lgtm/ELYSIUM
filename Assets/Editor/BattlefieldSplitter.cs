using System.Collections.Generic;
using System.IO;
using System.Linq;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class BattlefieldSplitter
{
    private const string Folder = "Assets/Scenes/Level1Tutorial/";
    private const string Source = Folder + "Battlefield.unity";
    public const string First = Folder + "Battlefield1.unity";
    public const string Second = Folder + "Battlefield2.unity";
    public const string Third = Folder + "Battlefield3.unity";
    private const string Underbelly = Folder + "Underbelly.unity";
    private const string Menu = Folder + "SceneElevator.unity";
    private const string Area3 = Folder + "Area3.unity";

    private const float HalfWidth = 27f;
    private const float WallHeight = 4f;
    private const float GateX = 215f;

    private static readonly string[] GlobalRoots =
    {
        "Player", "Main Camera", "Dawn Sun", "Moonlight", "Area Settings", "Post Processing", "Navigation", "Level Director", "Hand Dressing", "Sword Beam",
    };

    private struct Section
    {
        public string Path;
        public float MinX;
        public float MaxX;
        public string EntrySpawn;
        public float EntryX;
        public string NextScene;
        public string NextSpawn;
        public float ExitX;
        public string Stage;
        public string BurntGate;
        public string EntryGate;
        public float EntryGateX;
        public string ExitGate;
        public float ExitGateX;
        public float TriggerMinX;
        public float TriggerMaxX;
    }

    private static readonly Section[] Sections =
    {
        new Section { Path = First, MinX = 2f, MaxX = 67.5f, EntrySpawn = "FromArea3", EntryX = 6f, NextScene = Second, NextSpawn = "FromBattlefield1", ExitX = 66.5f, Stage = "Stage 1", BurntGate = null, ExitGate = "Gate 1", ExitGateX = 64f, TriggerMinX = 10f, TriggerMaxX = 62f },
        new Section { Path = Second, MinX = 88f, MaxX = 148.5f, EntrySpawn = "FromBattlefield1", EntryX = 92.5f, NextScene = Third, NextSpawn = "FromBattlefield2", ExitX = 147.5f, Stage = "Stage 2", BurntGate = "Gate 1", EntryGate = "Gate 1", EntryGateX = 90.5f, ExitGate = "Gate 2", ExitGateX = 145f, TriggerMinX = 95f, TriggerMaxX = 143f },
        new Section { Path = Third, MinX = 161.5f, MaxX = 241f, EntrySpawn = "FromBattlefield2", EntryX = 165f, NextScene = null, NextSpawn = null, ExitX = 0f, Stage = null, BurntGate = "Gate 2" },
    };

    private static GameObject stump;
    private static GameObject pine;
    private static GameObject grass;
    private static System.Random random;

    [MenuItem("Tools/Late Bloomers/Split Battlefield")]
    public static void Split()
    {
        if (!Application.isBatchMode && !EditorUtility.DisplayDialog("Split Battlefield",
                "Rebuild Battlefield1, Battlefield2 and Battlefield3 from Battlefield.unity? Hand edits made directly to the three split scenes will be lost.", "Split", "Cancel"))
            return;

        stump = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefab/Environment/PT_Fruit_Tree_01_stump.prefab");
        pine = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefab/Environment/PT_Pine_Tree_03_green.prefab");
        grass = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefab/Environment/PT_Grass_02.prefab");

        foreach (Section section in Sections)
            BuildSection(section);

        PointArea3AtFirst();
        UpdateBuildSettings();

        Verify(First, new Vector3(6f, 1f, 0f), new Vector3(60f, 1f, 0f));
        Verify(Second, new Vector3(93f, 1f, 0f), new Vector3(141f, 1f, 0f));
        ApplyForestWalls();
        Debug.Log("Battlefield split into three scenes");
    }

    private static readonly string[] ForestTrees =
    {
        "PT_Fruit_Tree_01_green", "PT_Fruit_Tree_01_green", "PT_Fruit_Tree_01_green", "PT_Fruit_Tree_01_green", "PT_Fruit_Tree_01_green",
        "PT_Fruit_Tree_01_apples", "PT_Fruit_Tree_01_apples", "PT_Fruit_Tree_01_green_cut", "PT_Fruit_Tree_01_green_cut",
        "PT_Fruit_Tree_01_pears", "PT_Fruit_Tree_01_plums", "PT_Pine_Tree_03_green_cut", "PT_Pine_Tree_03_green",
    };

    private static GameObject[] forestPrefabs;
    private static GameObject youngTree;
    private static GameObject logPile;

    [MenuItem("Tools/Late Bloomers/Apply Battlefield Forest Walls")]
    public static void ApplyForestWalls()
    {
        forestPrefabs = ForestTrees.Select(n => AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefab/Environment/" + n + ".prefab")).ToArray();
        youngTree = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefab/Environment/PT_Fruit_Tree_01_green_cut.prefab");
        stump = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefab/Environment/PT_Fruit_Tree_01_stump.prefab");
        logPile = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefab/Environment/PT_Fruit_Tree_01_logs.prefab");
        grass = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefab/Environment/PT_Grass_02.prefab");

        foreach (Section section in Sections)
        {
            random = new System.Random(section.Path.GetHashCode() ^ 7919);
            Scene scene = EditorSceneManager.OpenScene(section.Path, OpenSceneMode.Single);

            foreach (string name in new[] { "Clearing Edge", "Forest Wall", "Closed Ends" })
            {
                GameObject old = GameObject.Find(name);
                if (old != null)
                    Object.DestroyImmediate(old);
            }

            BuildForestWall(section);

            if (section.Path == Second)
                BlockNorthOfTower();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        Verify(First, new Vector3(6f, 1f, 0f), new Vector3(60f, 1f, 0f));
        Verify(Second, new Vector3(93f, 1f, 0f), new Vector3(141f, 1f, 0f));
        Debug.Log("Battlefield forest walls applied");
    }

    private static void BuildForestWall(Section section)
    {
        GameObject wall = new GameObject("Forest Wall");
        float sideEnd = section.NextScene != null ? section.MaxX + 3f : GateX - 3f;

        foreach (float side in new[] { -1f, 1f })
        {
            for (float x = section.MinX - 4f; x <= sideEnd; x += Range(2.4f, 3.4f))
                ForestColumn(wall.transform, new Vector3(x, 0f, side * (HalfWidth + 1f)), new Vector3(0f, 0f, side));
        }

        ForestEnd(wall.transform, section.MinX - 2.5f, -1f);
        if (section.NextScene != null)
            ForestEnd(wall.transform, section.MaxX + 2.5f, 1f);
    }

    private static void ForestEnd(Transform parent, float x, float outward)
    {
        float track = TrackZ(x);
        for (float z = -HalfWidth - 2f; z <= HalfWidth + 2f; z += Range(2.4f, 3.4f))
        {
            bool opening = Mathf.Abs(z - track) < 4.5f;
            ForestColumn(parent, new Vector3(x, 0f, z), new Vector3(outward, 0f, 0f), opening);
        }
    }

    private static void ForestColumn(Transform parent, Vector3 front, Vector3 outward, bool opening = false)
    {
        if (!opening)
        {
            Tree(parent, front + outward * Range(4.5f, 6.5f) + Jitter(1.2f), Range(1.05f, 1.35f));
            Tree(parent, front + outward * Range(2.2f, 3.6f) + Jitter(1.2f), Range(0.9f, 1.15f));

            if (random.NextDouble() < 0.6)
            {
                GameObject young = Place(youngTree, parent, front + outward * Range(0.4f, 1.4f) + Jitter(1f));
                young.transform.localScale *= Range(0.65f, 0.85f);
            }
        }
        else
        {
            Tree(parent, front + outward * Range(7f, 9f) + Jitter(1.5f), Range(1.1f, 1.4f));
        }

        for (int b = 0; b < (opening ? 1 : 3); b++)
        {
            GameObject brush = Place(grass, parent, front + outward * Range(-0.6f, 1.6f) + Jitter(1.3f));
            brush.transform.localScale *= Range(1.6f, 3f);
        }

        double roll = random.NextDouble();
        if (!opening && roll < 0.12)
            Place(stump, parent, front + outward * Range(0f, 1f) + Jitter(1f)).transform.localScale *= Range(0.9f, 1.3f);
        else if (!opening && roll < 0.2)
            Place(logPile, parent, front + outward * Range(0.2f, 1.2f) + Jitter(1f));
    }

    private static void Tree(Transform parent, Vector3 position, float scale)
    {
        GameObject prefab = forestPrefabs[random.Next(forestPrefabs.Length)];
        if (prefab == null)
            return;

        GameObject tree = Place(prefab, parent, position);
        tree.transform.localScale = Vector3.Scale(tree.transform.localScale, new Vector3(scale, scale * Range(0.95f, 1.1f), scale));
    }

    private static Vector3 Jitter(float amount)
    {
        return new Vector3(Range(-amount, amount), 0f, Range(-amount, amount));
    }

    private static void BlockNorthOfTower()
    {
        GameObject old = GameObject.Find("Tower Line Wall");
        if (old != null)
            Object.DestroyImmediate(old);

        Section section = Sections.First(s => s.Path == Second);
        const float wallZ = 14f;

        GameObject wall = new GameObject("Tower Line Wall");
        wall.transform.position = new Vector3((section.MinX + section.MaxX) * 0.5f, 6f, wallZ + 0.5f);
        wall.AddComponent<BoxCollider>().size = new Vector3(section.MaxX - section.MinX + 4f, 12f, 1f);

        foreach (StageDirector stage in Object.FindObjectsByType<StageDirector>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            SerializedObject serialized = new SerializedObject(stage);
            SerializedProperty waves = serialized.FindProperty("waves");
            for (int w = 0; w < waves.arraySize; w++)
            {
                SerializedProperty spawns = waves.GetArrayElementAtIndex(w).FindPropertyRelative("spawns");
                for (int s = 0; s < spawns.arraySize; s++)
                {
                    SerializedProperty position = spawns.GetArrayElementAtIndex(s).FindPropertyRelative("position");
                    Vector3 p = position.vector3Value;
                    if (p.z > wallZ - 3f)
                        position.vector3Value = new Vector3(p.x, p.y, wallZ - 3f - (p.z - wallZ) * 0.3f);
                }
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();

            BoxCollider trigger = stage.GetComponent<BoxCollider>();
            float southEdge = -HalfWidth;
            trigger.center = new Vector3(trigger.center.x, trigger.center.y, (southEdge + wallZ) * 0.5f);
            trigger.size = new Vector3(trigger.size.x, trigger.size.y, wallZ - southEdge);
        }
    }

    private static void BuildSection(Section section)
    {
        random = new System.Random(section.Path.GetHashCode());

        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(section.Path) != null)
        {
            File.Copy(Source, section.Path, true);
            AssetDatabase.ImportAsset(section.Path, ImportAssetOptions.ForceUpdate);
        }
        else
        {
            AssetDatabase.CopyAsset(Source, section.Path);
        }

        Scene scene = EditorSceneManager.OpenScene(section.Path, OpenSceneMode.Single);

        MoveGate(section.ExitGate, section.ExitGateX);
        MoveGate(section.EntryGate, section.EntryGateX);

        foreach (GameObject root in scene.GetRootGameObjects())
        {
            if (GlobalRoots.Contains(root.name) || root.name == "Boundaries")
                continue;

            Trim(root.transform, section);
        }

        RebuildBoundaries(section);
        CloseEnds(section);
        float playerY = MovePlayer(section);
        AddEntry(section, playerY);

        if (section.BurntGate != null)
            BurnGate(section.BurntGate, section.Stage == null);

        if (section.Stage != null)
            SetUpCombat(section);
        else
            SetUpGateWalk();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("Split built " + section.Path);
    }

    private static void MoveGate(string name, float x)
    {
        if (string.IsNullOrEmpty(name))
            return;

        GameObject gate = GameObject.Find(name);
        if (gate != null)
            gate.transform.position = new Vector3(x, gate.transform.position.y, gate.transform.position.z);
    }

    private static bool Outside(Vector3 center, Section section)
    {
        if (center.x < section.MinX - 1f || center.x > section.MaxX + 1f)
            return true;

        bool gateZone = center.x > GateX - 4f;
        return !gateZone && Mathf.Abs(center.z) > HalfWidth + 3f;
    }

    private static void Trim(Transform target, Section section)
    {
        if (target.name == "Dawn Field" || target.name.StartsWith("Gate 1") || target.name.StartsWith("Gate 2") || target.name == "Blast Gate")
        {
            if (target.name == "Dawn Field" || !Outside(target.position, section))
                return;

            Object.DestroyImmediate(target.gameObject);
            return;
        }

        Bounds bounds = SubtreeBounds(target);
        if (bounds.size == Vector3.zero)
        {
            if (target.childCount == 0)
            {
                if (Outside(target.position, section))
                    Object.DestroyImmediate(target.gameObject);
                return;
            }
        }

        bool atomic = target.GetComponent<Renderer>() != null || target.GetComponent<Collider>() != null || target.GetComponent<ParticleSystem>() != null ||
            target.GetComponent<StageGate>() != null || target.GetComponent<StageDirector>() != null || target.GetComponent<AreaExit>() != null ||
            target.GetComponent<RelayPylon>() != null || PrefabUtility.IsAnyPrefabInstanceRoot(target.gameObject) || target.childCount == 0;

        if (atomic || bounds.size.x < 12f)
        {
            Vector3 center = bounds.size == Vector3.zero ? target.position : bounds.center;
            if (Outside(center, section))
                Object.DestroyImmediate(target.gameObject);
            return;
        }

        foreach (Transform child in target.Cast<Transform>().ToArray())
            Trim(child, section);

        if (target.childCount == 0 && target.GetComponents<Component>().Length <= 1)
            Object.DestroyImmediate(target.gameObject);
    }

    private static Bounds SubtreeBounds(Transform target)
    {
        Renderer[] renderers = target.GetComponentsInChildren<Renderer>(true);
        Collider[] colliders = target.GetComponentsInChildren<Collider>(true);
        bool found = false;
        Bounds bounds = new Bounds(target.position, Vector3.zero);

        foreach (Renderer renderer in renderers)
        {
            if (!found) { bounds = renderer.bounds; found = true; }
            else bounds.Encapsulate(renderer.bounds);
        }

        foreach (Collider collider in colliders)
        {
            if (!found) { bounds = collider.bounds; found = true; }
            else bounds.Encapsulate(collider.bounds);
        }

        return found ? bounds : new Bounds(target.position, Vector3.zero);
    }

    private static void RebuildBoundaries(Section section)
    {
        GameObject old = GameObject.Find("Boundaries");
        if (old != null)
            Object.DestroyImmediate(old);

        GameObject boundaries = new GameObject("Boundaries");
        float length = section.MaxX - section.MinX;
        float centerX = (section.MinX + section.MaxX) * 0.5f;
        Wall(boundaries.transform, "South Wall", new Vector3(centerX, WallHeight * 0.5f, -HalfWidth - 0.5f), new Vector3(length, WallHeight, 1f));
        Wall(boundaries.transform, "North Wall", new Vector3(centerX, WallHeight * 0.5f, HalfWidth + 0.5f), new Vector3(length, WallHeight, 1f));
        Wall(boundaries.transform, "West Wall", new Vector3(section.MinX - 0.5f, WallHeight * 0.5f, 0f), new Vector3(1f, WallHeight, HalfWidth * 2f));
        Wall(boundaries.transform, "East Wall", new Vector3(section.MaxX + 0.5f, WallHeight * 0.5f, 0f), new Vector3(1f, WallHeight, HalfWidth * 2f));
    }

    private static void Wall(Transform parent, string name, Vector3 position, Vector3 size)
    {
        GameObject wall = new GameObject(name);
        wall.transform.SetParent(parent, false);
        wall.transform.position = position;
        wall.AddComponent<BoxCollider>().size = size;
    }

    private static void CloseEnds(Section section)
    {
        GameObject ends = new GameObject("Clearing Edge");

        if (section.NextScene != null)
            TreeWall(ends.transform, section.MaxX + 2f, 0f);

        TreeWall(ends.transform, section.MinX - 3.5f, 0f);

        float sideEnd = section.NextScene != null ? section.MaxX + 2f : GateX - 3f;
        foreach (float side in new[] { -1f, 1f })
        {
            for (float x = section.MinX - 2f; x <= sideEnd; x += Range(1.8f, 2.6f))
            {
                for (int row = 0; row < 2; row++)
                {
                    GameObject tree = Place(pine, ends.transform, new Vector3(x + Range(-0.5f, 0.5f), 0f, side * (HalfWidth + 1.5f + row * 2.2f + Range(-0.4f, 0.4f))));
                    tree.transform.localScale = Vector3.Scale(tree.transform.localScale, new Vector3(Range(0.8f, 1f), Range(1f, 1.4f), Range(0.8f, 1f)));
                }

                GameObject brush = Place(grass, ends.transform, new Vector3(x, 0f, side * (HalfWidth + Range(0f, 1f))));
                brush.transform.localScale *= Range(2.2f, 3.4f);
            }
        }
    }

    private static void TreeWall(Transform parent, float x, float gap)
    {
        for (float z = -HalfWidth; z <= HalfWidth; z += Range(1.8f, 2.6f))
        {
            if (Mathf.Abs(z) < gap)
                continue;

            for (int row = 0; row < 2; row++)
            {
                GameObject tree = Place(pine, parent, new Vector3(x + row * 2.2f + Range(-0.6f, 0.6f), 0f, z + Range(-0.5f, 0.5f)));
                tree.transform.localScale = Vector3.Scale(tree.transform.localScale, new Vector3(Range(0.8f, 1f), Range(1f, 1.4f), Range(0.8f, 1f)));
            }

            GameObject brush = Place(grass, parent, new Vector3(x - 1.5f + Range(-0.5f, 0.5f), 0f, z));
            brush.transform.localScale *= Range(2.2f, 3.4f);
        }
    }

    private static float MovePlayer(Section section)
    {
        PlayerController player = Object.FindAnyObjectByType<PlayerController>(FindObjectsInactive.Include);
        if (player == null)
            return 1f;

        float y = player.transform.position.y;
        player.transform.SetPositionAndRotation(new Vector3(section.EntryX, y, TrackZ(section.EntryX)), Quaternion.Euler(0f, 90f, 0f));
        return y;
    }

    private static void AddEntry(Section section, float playerY)
    {
        foreach (AreaSpawn existing in Object.FindObjectsByType<AreaSpawn>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            Object.DestroyImmediate(existing.gameObject);

        GameObject spawn = new GameObject("Spawn " + section.EntrySpawn);
        spawn.transform.position = new Vector3(section.EntryX, playerY, TrackZ(section.EntryX));
        AreaSpawn areaSpawn = spawn.AddComponent<AreaSpawn>();
        SerializedObject serialized = new SerializedObject(areaSpawn);
        serialized.FindProperty("spawnId").stringValue = section.EntrySpawn;
        serialized.ApplyModifiedPropertiesWithoutUndo();

        if (section.Path == First)
            return;

        GameObject seam = new GameObject("Burned Seam");
        for (float z = -HalfWidth + 1f; z <= HalfWidth - 1f; z += Range(2.4f, 3.4f))
        {
            if (Mathf.Abs(z - TrackZ(section.MinX + 3f)) < 5f)
                continue;

            GameObject charred = Place(stump, seam.transform, new Vector3(section.MinX + 3f + Range(-0.8f, 0.8f), 0f, z));
            charred.transform.localScale *= Range(1.1f, 1.6f);
        }
    }

    private static void BurnGate(string name, bool removeGate)
    {
        GameObject gate = GameObject.Find(name);
        if (gate == null)
            return;

        Vector3 position = gate.transform.position;
        Transform trees = gate.transform.Find("Trees");
        Transform wall = gate.transform.Find("Gate Wall");

        if (trees != null)
            Object.DestroyImmediate(trees.gameObject);
        if (wall != null)
            Object.DestroyImmediate(wall.gameObject);

        StageGate stageGate = gate.GetComponent<StageGate>();
        if (stageGate != null)
        {
            SerializedObject serialized = new SerializedObject(stageGate);
            serialized.FindProperty("treesToBurn").arraySize = 0;
            serialized.FindProperty("wallsToRemove").arraySize = 0;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        if (removeGate)
            Object.DestroyImmediate(gate);

        GameObject remains = new GameObject(name + " Remains");
        for (float z = -HalfWidth + 1.5f; z <= HalfWidth - 1.5f; z += Range(2.6f, 3.6f))
        {
            if (Mathf.Abs(z - TrackZ(position.x)) < 4f)
                continue;

            GameObject charred = Place(stump, remains.transform, new Vector3(position.x + Range(-0.7f, 0.7f), 0f, z));
            charred.transform.localScale *= Range(1f, 1.5f);
        }
    }

    private static void SetUpCombat(Section section)
    {
        StageDirector[] all = Object.FindObjectsByType<StageDirector>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        StageDirector stage = all.FirstOrDefault(s => s.name == section.Stage);

        foreach (StageDirector other in all)
        {
            if (other != stage)
                Object.DestroyImmediate(other.gameObject);
        }

        foreach (AreaExit oldExit in Object.FindObjectsByType<AreaExit>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            Object.DestroyImmediate(oldExit.gameObject);

        GameObject exit = new GameObject("Exit To " + Path.GetFileNameWithoutExtension(section.NextScene));
        exit.layer = LayerMask.NameToLayer("Ignore Raycast");
        exit.transform.position = new Vector3(section.ExitX, 2f, 0f);
        BoxCollider trigger = exit.AddComponent<BoxCollider>();
        trigger.isTrigger = true;
        trigger.size = new Vector3(2f, 4f, HalfWidth * 2f);
        exit.AddComponent<AreaExit>().EditorSetup(section.NextScene, section.NextSpawn, Menu);

        if (stage != null)
        {
            BoxCollider stageTrigger = stage.GetComponent<BoxCollider>();
            stageTrigger.center = new Vector3((section.TriggerMinX + section.TriggerMaxX) * 0.5f, 2f, 0f);
            stageTrigger.size = new Vector3(section.TriggerMaxX - section.TriggerMinX, 4f, HalfWidth * 2f);

            Transform respawn = new SerializedObject(stage).FindProperty("respawnPoint").objectReferenceValue as Transform;
            if (respawn != null)
                respawn.position = new Vector3(section.EntryX, respawn.position.y, TrackZ(section.EntryX));
        }

        LevelDirector director = Object.FindAnyObjectByType<LevelDirector>(FindObjectsInactive.Include);
        if (director != null && stage != null)
        {
            SerializedObject serialized = new SerializedObject(director);
            GameObject sword = serialized.FindProperty("playerSword").objectReferenceValue as GameObject;
            NavMeshSurface surface = serialized.FindProperty("navigation").objectReferenceValue as NavMeshSurface;
            director.EditorSetup(new[] { stage }, sword, surface);
            director.EditorSetupFinish(string.Empty, string.Empty, exit);
        }
    }

    private static void SetUpGateWalk()
    {
        foreach (StageDirector stage in Object.FindObjectsByType<StageDirector>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            Object.DestroyImmediate(stage.gameObject);

        LevelDirector director = Object.FindAnyObjectByType<LevelDirector>(FindObjectsInactive.Include);
        if (director != null)
        {
            GameObject sword = new SerializedObject(director).FindProperty("playerSword").objectReferenceValue as GameObject;
            Object.DestroyImmediate(director.gameObject);
            if (sword != null)
                sword.SetActive(true);
        }

        GameObject navigation = GameObject.Find("Navigation");
        if (navigation != null)
            Object.DestroyImmediate(navigation);

        foreach (RelayPylon pylon in Object.FindObjectsByType<RelayPylon>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            SerializedObject serialized = new SerializedObject(pylon);
            Renderer band = serialized.FindProperty("core").objectReferenceValue as Renderer;
            Material dead = serialized.FindProperty("disabledMaterial").objectReferenceValue as Material;
            Light glow = serialized.FindProperty("glow").objectReferenceValue as Light;

            if (band != null && dead != null)
                band.sharedMaterial = dead;
            if (glow != null)
                glow.enabled = false;

            Transform core = pylon.transform.Find("Core");
            if (core != null && dead != null)
                core.GetComponent<Renderer>().sharedMaterial = dead;

            HackableEnemy hackable = pylon.GetComponent<HackableEnemy>();
            Object.DestroyImmediate(pylon);
            if (hackable != null)
                Object.DestroyImmediate(hackable);
        }

        GameObject gateObject = GameObject.Find("Blast Gate");
        StageGate gate = gateObject != null ? gateObject.GetComponent<StageGate>() : null;
        if (gate == null)
            return;

        GameObject sensor = new GameObject("Gate Proximity");
        sensor.layer = LayerMask.NameToLayer("Ignore Raycast");
        sensor.transform.position = new Vector3(GateX - 10f, 2f, 0f);
        BoxCollider trigger = sensor.AddComponent<BoxCollider>();
        trigger.isTrigger = true;
        trigger.size = new Vector3(14f, 4f, 26f);
        sensor.AddComponent<ProximityGate>().EditorSetup(gate);

        foreach (AreaExit exit in Object.FindObjectsByType<AreaExit>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            exit.EditorSetup(Underbelly, "FromBattlefield", Menu);

        BuildFactoryMouth();
    }

    private static void BuildFactoryMouth()
    {
        Material dark = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/TestSceneTower/TowerConcreteDark.mat");
        Material panel = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/TestSceneTower/TowerMegaPanel.mat");
        Material hazard = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/TestSceneTower/TowerHazardStripe.mat");
        Material neon = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Scenetest2/S2Neon.mat");
        Material darkness = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Scenetest2/S2Darkness.mat") ?? dark;

        GameObject mouth = new GameObject("Factory Mouth");
        float start = GateX + 2f;
        float end = 242f;
        float length = end - start;
        float center = (start + end) * 0.5f;

        Cube(mouth.transform, "Tunnel Floor", new Vector3(center, 0.03f, 0f), new Vector3(length, 0.06f, 16f), dark);
        Cube(mouth.transform, "Tunnel Roof", new Vector3(center, 13.5f, 0f), new Vector3(length, 1f, 18f), panel);
        foreach (float side in new[] { -1f, 1f })
        {
            Cube(mouth.transform, "Tunnel Wall", new Vector3(center, 7f, side * 8.5f), new Vector3(length, 14f, 1f), panel);
            Cube(mouth.transform, "Tunnel Hazard", new Vector3(center, 0.8f, side * 7.95f), new Vector3(length, 0.5f, 0.06f), hazard);
            Cube(mouth.transform, "Tunnel Neon", new Vector3(center, 9f, side * 7.95f), new Vector3(length, 0.12f, 0.05f), neon);
        }

        Cube(mouth.transform, "Descent Darkness", new Vector3(end - 0.5f, 7f, 0f), new Vector3(1f, 14f, 16f), darkness);
        for (float x = start + 3f; x < end - 2f; x += 4f)
            Cube(mouth.transform, "Floor Guide", new Vector3(x, 0.08f, 0f), new Vector3(1.2f, 0.03f, 0.2f), neon);

        Light glow = new GameObject("Tunnel Light").AddComponent<Light>();
        glow.transform.SetParent(mouth.transform, false);
        glow.transform.position = new Vector3(center, 6f, 0f);
        glow.type = LightType.Point;
        glow.color = new Color(0.35f, 0.9f, 1f);
        glow.intensity = 1.2f;
        glow.range = 16f;
    }

    private static void Cube(Transform parent, string name, Vector3 position, Vector3 size, Material material)
    {
        GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
        cube.name = name;
        cube.transform.SetParent(parent, false);
        cube.transform.position = position;
        cube.transform.localScale = size;
        if (material != null)
            cube.GetComponent<Renderer>().sharedMaterial = material;
        Object.DestroyImmediate(cube.GetComponent<Collider>());
    }

    private static void PointArea3AtFirst()
    {
        Scene area3 = EditorSceneManager.OpenScene(Area3, OpenSceneMode.Single);
        foreach (GameObject root in area3.GetRootGameObjects())
        {
            Area3Encounter encounter = root.GetComponentInChildren<Area3Encounter>(true);
            if (encounter == null)
                continue;

            SerializedObject serialized = new SerializedObject(encounter);
            serialized.FindProperty("nextScene").stringValue = First;
            serialized.FindProperty("nextSpawnId").stringValue = "FromArea3";
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        EditorSceneManager.MarkSceneDirty(area3);
        EditorSceneManager.SaveScene(area3);
    }

    private static void UpdateBuildSettings()
    {
        List<EditorBuildSettingsScene> scenes = EditorBuildSettings.scenes.ToList();
        scenes.RemoveAll(s => s.path == First || s.path == Second || s.path == Third || s.path == Source);

        int area3Index = scenes.FindIndex(s => s.path == Area3);
        int insert = area3Index >= 0 ? area3Index + 1 : scenes.Count;
        scenes.Insert(insert, new EditorBuildSettingsScene(Third, true));
        scenes.Insert(insert, new EditorBuildSettingsScene(Second, true));
        scenes.Insert(insert, new EditorBuildSettingsScene(First, true));
        scenes.Add(new EditorBuildSettingsScene(Source, false));
        EditorBuildSettings.scenes = scenes.ToArray();
        AssetDatabase.SaveAssets();
    }

    private static void Verify(string path, Vector3 from, Vector3 to)
    {
        EditorSceneManager.OpenScene(path, OpenSceneMode.Single);

        foreach (StageGate gate in Object.FindObjectsByType<StageGate>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            gate.gameObject.SetActive(false);

        PlayerController player = Object.FindAnyObjectByType<PlayerController>(FindObjectsInactive.Include);
        if (player != null)
            player.gameObject.SetActive(false);

        UnityEngine.AI.NavMesh.RemoveAllNavMeshData();
        NavMeshSurface surface = Object.FindAnyObjectByType<NavMeshSurface>();
        if (surface == null)
        {
            Debug.Log("SPLITCHECK " + path + " has no navigation");
            return;
        }

        surface.BuildNavMesh();
        bool startFound = UnityEngine.AI.NavMesh.SamplePosition(from, out UnityEngine.AI.NavMeshHit start, 3f, UnityEngine.AI.NavMesh.AllAreas);
        bool endFound = UnityEngine.AI.NavMesh.SamplePosition(to, out UnityEngine.AI.NavMeshHit end, 3f, UnityEngine.AI.NavMesh.AllAreas);
        UnityEngine.AI.NavMeshPath navPath = new UnityEngine.AI.NavMeshPath();
        bool complete = startFound && endFound && UnityEngine.AI.NavMesh.CalculatePath(start.position, end.position, UnityEngine.AI.NavMesh.AllAreas, navPath) && navPath.status == UnityEngine.AI.NavMeshPathStatus.PathComplete;
        Debug.Log($"SPLITCHECK {path} pathComplete={complete}");

        UnityEngine.AI.NavMesh.RemoveAllNavMeshData();
        EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
    }

    private static GameObject Place(GameObject prefab, Transform parent, Vector3 position)
    {
        GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        instance.transform.position = position;
        instance.transform.rotation = Quaternion.Euler(0f, Range(0f, 360f), 0f);
        return instance;
    }

    private static float Range(float min, float max)
    {
        return min + (float)random.NextDouble() * (max - min);
    }

    private static float TrackZ(float x)
    {
        return BattlefieldBuilder.TrackZ(x);
    }
}

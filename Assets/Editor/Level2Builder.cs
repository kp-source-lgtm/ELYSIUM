using System.Collections.Generic;
using System.Linq;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

public static class Level2Builder
{
    private const string LevelFolder = "Assets/Scenes/Level1Tutorial";
    private const string UnderbellySource = "Assets/Scenes/Level1Tutorial/TestSceneTower.unity";
    private const string TowerSource = "Assets/Scenes/Level1Tutorial/Scenetest2.unity";
    private const string UnderbellyScene = LevelFolder + "/Underbelly.unity";
    private const string TowerScene = LevelFolder + "/Tower.unity";
    private const string BattlefieldScene = "Assets/Scenes/Level1Tutorial/Battlefield3.unity";
    private const string FinaleScene = "Assets/Scenes/Level1Tutorial/Summit.unity";
    private const string BossArenaScene = LevelFolder + "/BossArena.unity";
    private const string MenuScene = "Assets/Scenes/Level1Tutorial/SceneElevator.unity";

    private const float PlayerHeight = 1.1f;
    private const float EnemyHeight = 1f;

    private static GameObject melee;
    private static GameObject ranged;
    private static GameObject controller;
    private static Material panel;
    private static Material metal;
    private static Material rust;
    private static Material trim;
    private static Material hazard;
    private static Material neonDead;
    private static Material warningLamp;
    private static Material neon;
    private static Material darkness;

    [MenuItem("Tools/Late Bloomers/Build Level 2/Underbelly")]
    public static void BuildUnderbellyMenu()
    {
        if (Confirm(UnderbellyScene))
            BuildUnderbelly();
    }

    [MenuItem("Tools/Late Bloomers/Build Level 2/Tower")]
    public static void BuildTowerMenu()
    {
        if (Confirm(TowerScene))
            BuildTower();
    }

    public static void BuildAll()
    {
        BuildUnderbelly();
        BuildTower();
        BuildBossArena();
        PointBattlefieldAtUnderbelly();
        Verify(UnderbellyScene, new Vector3(0f, PlayerHeight, -16.5f), new Vector3(14.5f, PlayerHeight, -2.5f));
        Verify(TowerScene, new Vector3(0f, PlayerHeight, -17f), new Vector3(0f, PlayerHeight, 20.5f));
    }

    private static bool Confirm(string path)
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return false;

        return AssetDatabase.LoadAssetAtPath<SceneAsset>(path) == null ||
            EditorUtility.DisplayDialog("Build Level 2",
                System.IO.Path.GetFileName(path) + " already exists. Rebuild it from scratch? Any changes made to it by hand will be lost.",
                "Rebuild", "Cancel");
    }

    private class Palette
    {
        public Material Frame;
        public Material Leaf;
        public Material Stripe;
        public Material Housing;
        public Material Accent;
        public Material Dead;
        public Material Lamp;
        public Material Grime;
    }

    private static Palette UnderbellyPalette()
    {
        const string T = "Assets/Materials/TestSceneTower/";
        return new Palette
        {
            Frame = Load<Material>(T + "TowerPaintYellow.mat"),
            Leaf = Load<Material>(T + "TowerMegaPanel.mat"),
            Stripe = Load<Material>(T + "TowerHazardStripe.mat"),
            Housing = Load<Material>(T + "TowerMetal.mat"),
            Accent = Load<Material>(T + "TowerRust.mat"),
            Dead = Load<Material>(T + "TowerNeonDead.mat"),
            Lamp = Load<Material>(T + "TowerWarningLamp.mat"),
            Grime = Load<Material>(T + "TowerWetStain.mat"),
        };
    }

    private static Palette TowerPalette()
    {
        const string F = "Assets/Materials/Scenetest2/";
        return new Palette
        {
            Frame = trim,
            Leaf = panel,
            Stripe = hazard,
            Housing = metal,
            Accent = rust,
            Dead = neonDead,
            Lamp = warningLamp,
            Grime = Load<Material>(F + "S2Soil.mat"),
        };
    }

    public static void BuildUnderbelly()
    {
        if (!LoadAssets())
            return;

        Palette palette = UnderbellyPalette();
        Scene scene = CopyAndStrip(UnderbellySource, UnderbellyScene);
        RenameRoot(scene, "TestSceneTower", "Underbelly Environment");
        PlacePlayer(new Vector3(0f, PlayerHeight, -16.5f), 0f);
        Spawn("Spawn From Battlefield", "FromBattlefield", new Vector3(0f, PlayerHeight, -16.5f));
        BreachedBlastDoor("Entry Blast Door", new Vector3(0f, 0f, -23.4f), 7f, 6f, -1f, palette);
        ConcealUnderbellySouth(palette);
        Material underbellyFog = EdgeFogMaterial("EdgeFogUnderbelly", new Color(0.06f, 0.085f, 0.08f, 1f));
        EdgeFog("South Edge Fog", new Vector3(0f, 0f, -24.8f), 0f, 48f, 7.5f, underbellyFog);

        GameObject exit;
        StageGate door = FreightLift("Exit Freight Lift", new Vector3(16.4f, 0f, -2.5f), -90f, 7f, 5f, 0.8f, palette, false, TowerScene, "FromUnderbelly", out exit);
        ConcealUnderbellyEast(palette);
        EdgeFog("East Edge Fog", new Vector3(17.5f, 0f, -2.5f), -90f, 30f, 7f, underbellyFog);
        GuidePath(exit.transform, 2f, 0.03f, palette, new Vector3(1f, 0f, -14f), new Vector3(1f, 0f, -2.5f), new Vector3(13.5f, 0f, -2.5f));

        StageDirector[] stages =
        {
            Stage("Underbelly Encounter", "", -13.5f, 24f, -16.5f, 0f, null, door, new[]
            {
                Wave(0, 2f, M(-12, -6), M(8, -9), M(-4, 6), R(-14, 14), R(10, 16), C(0, 12)),
                Wave(0, 4f, M(-14, 2), M(6, 8), M(-6, 18), R(4, 22)),
            }),
        };

        Director(stages, "Underbelly cleared", string.Empty, exit);
        Save(scene, UnderbellyScene, BattlefieldScene);
    }

    public static void BuildTower()
    {
        if (!LoadAssets())
            return;

        Palette palette = TowerPalette();
        Palette arrival = UnderbellyPalette();
        Scene scene = CopyAndStrip(TowerSource, TowerScene);
        RenameRoot(scene, "TestScene2 Factory Underbelly", "Tower Environment");
        GreyFloor(scene);
        PlacePlayer(new Vector3(0f, PlayerHeight, -17f), 0f);
        Spawn("Spawn From Underbelly", "FromUnderbelly", new Vector3(0f, PlayerHeight, -17f));
        ArrivalLift("Arrival Freight Lift", new Vector3(0f, 0f, -23.2f), 0f, 7f, 5f, 1.2f, arrival);
        ConcealTowerSouth(palette);
        Material towerFog = EdgeFogMaterial("EdgeFogTower", new Color(0.12f, 0.17f, 0.18f, 1f));
        EdgeFog("South Edge Fog", new Vector3(0f, 0f, -24.65f), 0f, 48f, 7f, towerFog);

        GameObject exit;
        StageGate door = FreightLift("Exit Lift Cage", new Vector3(0f, 0f, 22.6f), 180f, 8f, 6f, 0.8f, palette, true, BossArenaScene, "FromTower", out exit);
        EdgeFog("North Edge Fog", new Vector3(0f, 0f, 23.7f), 180f, 30f, 8f, towerFog);
        GuidePath(exit.transform, 2.4f, 0.03f, palette, new Vector3(0f, 0f, -15f), new Vector3(0f, 0f, 20.5f));

        StageDirector[] stages =
        {
            Stage("Tower Encounter", "", -14f, 21f, -17f, 0f, null, door, new[]
            {
                Wave(0, 2f, M(-8, -8), M(8, -10), M(0, -2), R(10, 6), R(-10, 4), C(0, 10)),
                Wave(0, 4f, M(-8, 14), M(8, 16), R(-4, 18), C(6, 12)),
            }),
        };

        Director(stages, "Level 2 cleared", string.Empty, exit);
        Save(scene, TowerScene, UnderbellyScene);
    }

    private static void RenameRoot(Scene scene, string from, string to)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            if (root.name == from)
                root.name = to;
        }
    }

    private static Transform GateRoot(string name, Vector3 basePoint, float yaw)
    {
        GameObject root = new GameObject(name);
        root.transform.SetPositionAndRotation(basePoint, Quaternion.Euler(0f, yaw, 0f));
        return root.transform;
    }

    private static void LiftFrame(Transform root, float width, float height, float depth, Palette palette, bool cage)
    {
        foreach (float side in new[] { -1f, 1f })
        {
            float x = side * (width * 0.5f + 0.55f);
            Block(root, "Frame Post", new Vector3(x, height * 0.5f, 0f), new Vector3(1.1f, height, 1.3f), palette.Frame, true);
            Block(root, "Post Chevron", new Vector3(x, 0.7f, 0.67f), new Vector3(1.1f, 1.2f, 0.05f), palette.Stripe, false);
            Block(root, "Post Bolt Plate", new Vector3(x, height * 0.55f, 0.67f), new Vector3(0.7f, 2.2f, 0.05f), palette.Housing, false);
            Block(root, "Post Grime", new Vector3(x + side * 0.2f, height * 0.35f, 0.68f), new Vector3(0.35f, height * 0.5f, 0.04f), palette.Grime, false);

            if (cage)
            {
                Block(root, "Shaft Rail", new Vector3(side * (width * 0.5f + 0.2f), height + 4f, -0.45f), new Vector3(0.3f, 8f, 0.3f), palette.Housing, false);
                for (float y = height + 1.5f; y < height + 8f; y += 1.4f)
                    Block(root, "Rail Brace", new Vector3(0f, y, -0.45f), new Vector3(width + 0.7f, 0.12f, 0.12f), palette.Accent, false);
            }
        }

        Block(root, "Header Beam", new Vector3(0f, height + 0.6f, 0f), new Vector3(width + 2.2f, 1.2f, 1.3f), palette.Frame, true);
        Block(root, "Header Chevron", new Vector3(0f, height + 0.25f, 0.67f), new Vector3(width + 2.2f, 0.35f, 0.05f), palette.Stripe, false);
        Block(root, "Motor Housing", new Vector3(0f, height + 1.8f, -0.2f), new Vector3(width * 0.6f, 1.4f, 1.4f), palette.Housing, false);
        Block(root, "Motor Rust", new Vector3(0f, height + 1.8f, 0.52f), new Vector3(width * 0.6f + 0.05f, 0.3f, 0.05f), palette.Accent, false);
        Block(root, "Lift Floor", new Vector3(0f, 0.05f, -depth * 0.5f), new Vector3(width, 0.1f, depth), palette.Housing, false);
        Block(root, "Lift Shaft Darkness", new Vector3(0f, height * 0.5f, -depth - 0.1f), new Vector3(width + 1f, height + 0.4f, 0.2f), darkness, false);

        if (cage)
        {
            foreach (float side in new[] { -1f, 1f })
            {
                for (float y = 1.2f; y < height; y += 1.2f)
                    Block(root, "Cage Bar", new Vector3(side * (width * 0.5f - 0.1f), y, -depth * 0.5f), new Vector3(0.1f, 0.1f, depth), palette.Accent, false);
            }
        }
    }

    private static StageGate FreightLift(string name, Vector3 basePoint, float yaw, float width, float height, float depth, Palette palette, bool cage, string nextScene, string nextSpawn, out GameObject exit)
    {
        Transform root = GateRoot(name, basePoint, yaw);
        LiftFrame(root, width, height, depth, palette, cage);

        foreach (float side in new[] { -1f, 1f })
        {
            Block(root, "Dead Frame Neon", new Vector3(side * (width * 0.5f + 0.02f), height * 0.5f, 0.68f), new Vector3(0.12f, height - 1f, 0.05f), palette.Dead, false);
            Block(root, "Dead Lamp", new Vector3(side * (width * 0.5f + 0.55f), height + 1.45f, 0.75f), new Vector3(0.35f, 0.35f, 0.35f), palette.Dead, false);
        }

        Transform[] doors = new Transform[2];
        Vector3[] offsets = new Vector3[2];
        for (int i = 0; i < 2; i++)
        {
            float side = i == 0 ? -1f : 1f;
            GameObject leaf = Block(root, "Freight Door", new Vector3(side * width * 0.25f, height * 0.5f, 0f), new Vector3(width * 0.5f, height, 0.45f), palette.Leaf, true);
            for (int rib = 0; rib < 3; rib++)
                Block(leaf.transform, "Door Rib", new Vector3(0f, -0.3f + rib * 0.3f, 0.6f), new Vector3(0.92f, 0.04f, 0.15f), palette.Housing, false);
            Block(leaf.transform, "Door Chevron", new Vector3(0f, -0.43f, 0.6f), new Vector3(1f, 0.08f, 0.12f), palette.Stripe, false);
            Block(leaf.transform, "Door Seam", new Vector3(-side * 0.48f, 0f, 0.6f), new Vector3(0.03f, 0.96f, 0.12f), palette.Dead, false);
            doors[i] = leaf.transform;
            offsets[i] = new Vector3(side * (width * 0.5f + 0.3f), 0f, 0f);
        }

        GameObject blocker = new GameObject("Door Blocker");
        blocker.transform.SetParent(root, false);
        blocker.transform.localPosition = new Vector3(0f, height * 0.5f, 0f);
        blocker.AddComponent<BoxCollider>().size = new Vector3(width, height, 0.8f);

        StageGate gate = root.gameObject.AddComponent<StageGate>();
        gate.EditorSetup(new Transform[0], new[] { blocker }, null);
        gate.EditorSetupDoors(doors, offsets, 2.5f);
        SerializedObject serializedGate = new SerializedObject(gate);
        serializedGate.FindProperty("burnDuration").floatValue = 0.2f;
        serializedGate.ApplyModifiedPropertiesWithoutUndo();

        exit = new GameObject("Exit To " + System.IO.Path.GetFileNameWithoutExtension(nextScene));
        exit.layer = LayerMask.NameToLayer("Ignore Raycast");
        exit.transform.SetParent(root, false);
        BoxCollider trigger = exit.AddComponent<BoxCollider>();
        trigger.isTrigger = true;
        trigger.center = new Vector3(0f, 2f, -0.6f - Mathf.Min(depth, 0.6f) * 0.5f);
        trigger.size = new Vector3(width, 4f, 0.6f);
        exit.AddComponent<AreaExit>().EditorSetup(nextScene, nextSpawn, MenuScene);

        foreach (float side in new[] { -1f, 1f })
        {
            GameObject lamp = Block(exit.transform, "Exit Lamp", new Vector3(side * (width * 0.5f + 0.55f), height + 1.45f, 0.78f), new Vector3(0.36f, 0.36f, 0.36f), palette.Lamp, false);
            FlickerLamp flicker = lamp.AddComponent<FlickerLamp>();
            flicker.TargetRenderer = lamp.GetComponent<Renderer>();
            flicker.EmissionColor = new Color(3f, 0.35f, 0.1f);
            Light lampLight = new GameObject("Lamp Light").AddComponent<Light>();
            lampLight.transform.SetParent(lamp.transform, false);
            lampLight.type = LightType.Point;
            lampLight.color = new Color(1f, 0.3f, 0.12f);
            lampLight.intensity = 1.6f;
            lampLight.range = 6f;

            Block(exit.transform, "Lit Frame Neon", new Vector3(side * (width * 0.5f + 0.02f), height * 0.5f, 0.7f), new Vector3(0.12f, height - 1f, 0.05f), neon, false);
        }

        Light glow = new GameObject("Lift Glow").AddComponent<Light>();
        glow.transform.SetParent(exit.transform, false);
        glow.transform.localPosition = new Vector3(0f, height * 0.6f, 1.5f);
        glow.type = LightType.Point;
        glow.color = new Color(0.35f, 0.95f, 1f);
        glow.intensity = 2.5f;
        glow.range = 9f;

        return gate;
    }

    private static void ArrivalLift(string name, Vector3 basePoint, float yaw, float width, float height, float depth, Palette palette, bool cage = false)
    {
        Transform root = GateRoot(name, basePoint, yaw);
        LiftFrame(root, width, height, depth, palette, cage);

        foreach (float side in new[] { -1f, 1f })
        {
            Block(root, "Frame Neon", new Vector3(side * (width * 0.5f + 0.02f), height * 0.5f, 0.68f), new Vector3(0.12f, height - 1f, 0.05f), neon, false);
            GameObject leaf = Block(root, "Open Freight Door", new Vector3(side * (width * 0.75f + 0.3f), height * 0.5f, -0.3f), new Vector3(width * 0.5f, height, 0.45f), palette.Leaf, true);
            Block(leaf.transform, "Door Chevron", new Vector3(0f, -0.43f, 0.6f), new Vector3(1f, 0.08f, 0.12f), palette.Stripe, false);
        }

        GameObject back = new GameObject("Lift Back Wall");
        back.transform.SetParent(root, false);
        back.transform.localPosition = new Vector3(0f, height * 0.5f, -depth);
        back.AddComponent<BoxCollider>().size = new Vector3(width, height, 0.4f);

        Light glow = new GameObject("Lift Glow").AddComponent<Light>();
        glow.transform.SetParent(root, false);
        glow.transform.localPosition = new Vector3(0f, height * 0.7f, 1.6f);
        glow.type = LightType.Point;
        glow.color = new Color(0.35f, 0.95f, 1f);
        glow.intensity = 1.6f;
        glow.range = 8f;
    }

    private static void ConcealUnderbellySouth(Palette palette)
    {
        Material teal = Load<Material>("Assets/Materials/TestSceneTower/TowerPaintTeal.mat");
        Material cream = Load<Material>("Assets/Materials/TestSceneTower/TowerCreamPaint.mat");
        GameObject root = new GameObject("South Concealment");

        float[] stackX = { -15.5f, -10f, 10f, 15.5f };
        for (int i = 0; i < stackX.Length; i++)
        {
            Material shell = i % 3 == 0 ? teal : (i % 3 == 1 ? palette.Frame : cream);
            Container(root.transform, new Vector3(stackX[i], 1.3f, -27f), new Vector3(5f, 2.6f, 2.5f), shell, palette, i * 7f - 10f);
            Container(root.transform, new Vector3(stackX[i] + (i % 2 == 0 ? 0.6f : -0.6f), 3.95f, -27.3f), new Vector3(5f, 2.6f, 2.5f), i % 2 == 0 ? palette.Accent : teal, palette, -i * 5f + 6f);
        }

        foreach (float y in new[] { 5.4f, 6f, 6.6f })
        {
            GameObject pipe = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            pipe.name = "Overhead Pipe";
            pipe.transform.SetParent(root.transform, false);
            pipe.transform.position = new Vector3(0f, y, -26f - (y - 5.4f) * 0.5f);
            pipe.transform.rotation = Quaternion.Euler(0f, 0f, 90f);
            pipe.transform.localScale = new Vector3(0.5f, 19f, 0.5f);
            pipe.GetComponent<Renderer>().sharedMaterial = y > 5.8f ? palette.Housing : palette.Accent;
            Object.DestroyImmediate(pipe.GetComponent<Collider>());
        }

        Block(root.transform, "South Void Floor", new Vector3(0f, -0.6f, -34f), new Vector3(46f, 0.2f, 18f), darkness, false);
        Block(root.transform, "South Void Curtain", new Vector3(0f, 6f, -30.5f), new Vector3(46f, 14f, 0.2f), darkness, false);
    }

    private static void ConcealUnderbellyEast(Palette palette)
    {
        Material teal = Load<Material>("Assets/Materials/TestSceneTower/TowerPaintTeal.mat");
        GameObject root = new GameObject("East Concealment");
        Container(root.transform, new Vector3(16.8f, 1.3f, 4.2f), new Vector3(2.4f, 2.6f, 4.5f), teal, palette, 4f);
        Container(root.transform, new Vector3(16.9f, 3.9f, 3.6f), new Vector3(2.4f, 2.6f, 4.5f), palette.Accent, palette, -6f);
        Container(root.transform, new Vector3(16.8f, 1.3f, -9.4f), new Vector3(2.4f, 2.6f, 4.5f), palette.Frame, palette, -3f);
        Block(root.transform, "East Void Curtain", new Vector3(20.2f, 4f, -2.5f), new Vector3(0.2f, 9f, 20f), darkness, false);
        Block(root.transform, "East Void Floor", new Vector3(23f, -0.6f, -2.5f), new Vector3(6f, 0.2f, 20f), darkness, false);
    }

    private static Material EdgeFogMaterial(string name, Color color)
    {
        const string Folder = "Assets/Materials/EdgeFog";
        if (!AssetDatabase.IsValidFolder(Folder))
            AssetDatabase.CreateFolder("Assets/Materials", "EdgeFog");

        string path = Folder + "/" + name + ".mat";
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(Shader.Find("LateBloomers/EdgeFog"));
            AssetDatabase.CreateAsset(material, path);
        }

        material.shader = Shader.Find("LateBloomers/EdgeFog");
        material.SetColor("_Color", color);
        material.SetFloat("_Density", 0.3f);
        material.SetFloat("_Ramp", 0.08f);
        material.SetFloat("_SideFade", 0.08f);
        EditorUtility.SetDirty(material);
        AssetDatabase.SaveAssets();
        return material;
    }

    private static void EdgeFog(string name, Vector3 linePoint, float yaw, float width, float height, Material material)
    {
        const float Depth = 24f;
        const float Spacing = 0.4f;
        Transform root = GateRoot(name, linePoint, yaw);

        for (float y = 0.05f; y <= height; y += Spacing)
        {
            GameObject layer = GameObject.CreatePrimitive(PrimitiveType.Quad);
            layer.name = "Fog Layer";
            Object.DestroyImmediate(layer.GetComponent<Collider>());
            layer.transform.SetParent(root, false);
            layer.transform.localPosition = new Vector3(0f, y, -Depth * 0.5f);
            layer.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            layer.transform.localScale = new Vector3(width, Depth, 1f);
            MeshRenderer renderer = layer.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            renderer.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
        }
    }

    private static void GreyFloor(Scene scene)
    {
        const string Folder = "Assets/Materials/Tower";
        if (!AssetDatabase.IsValidFolder(Folder))
            AssetDatabase.CreateFolder("Assets/Materials", "Tower");

        Color grey = TowerFloorGrey;
        Material tileGrey = GreyVariant(Load<Material>("Assets/Materials/Scenetest2/S2Tile.mat"), Folder + "/TowerTileGrey.mat", grey);
        Material crackedGrey = GreyVariant(Load<Material>("Assets/Materials/Scenetest2/S2TileCracked.mat"), Folder + "/TowerTileCrackedGrey.mat", TowerFloorCrackedGrey);
        Material mossyGrey = GreyVariant(Load<Material>("Assets/Materials/Scenetest2/S2TileMossy.mat"), Folder + "/TowerTileMossyGrey.mat", grey);

        foreach (GameObject root in scene.GetRootGameObjects())
        {
            foreach (Renderer renderer in root.GetComponentsInChildren<Renderer>(true))
            {
                Material[] materials = renderer.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < materials.Length; i++)
                {
                    if (materials[i] == null)
                        continue;

                    Material replacement = materials[i].name == "S2Tile" ? tileGrey : materials[i].name == "S2TileCracked" ? crackedGrey : materials[i].name == "S2TileMossy" ? mossyGrey : null;
                    if (replacement != null)
                    {
                        materials[i] = replacement;
                        changed = true;
                    }
                }

                if (changed)
                    renderer.sharedMaterials = materials;
            }
        }
    }

    private static readonly Color TowerFloorGrey = new Color(0.3f, 0.305f, 0.31f, 1f);
    private static readonly Color TowerFloorCrackedGrey = new Color(0.25f, 0.255f, 0.26f, 1f);
    private static readonly Color ArenaFloorGrey = new Color(0.3f, 0.305f, 0.31f, 1f);
    private static readonly Color ArenaFloorCrackedGrey = new Color(0.24f, 0.245f, 0.25f, 1f);
    private const float FloorSmoothness = 0.15f;

    private static Material GreyVariant(Material source, string path, Color grey)
    {
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(source);
            AssetDatabase.CreateAsset(material, path);
        }

        material.CopyPropertiesFromMaterial(source);
        if (material.HasProperty("_Color"))
            material.SetColor("_Color", grey);
        if (material.HasProperty("_BaseColor"))
            material.SetColor("_BaseColor", grey);
        if (material.HasProperty("_Glossiness"))
            material.SetFloat("_Glossiness", FloorSmoothness);
        if (material.HasProperty("_Metallic"))
            material.SetFloat("_Metallic", 0f);
        EditorUtility.SetDirty(material);
        AssetDatabase.SaveAssets();
        return material;
    }

    private static void ConcealTowerSouth(Palette palette)
    {
        Material teal = Load<Material>("Assets/Materials/Scenetest2/S2Teal.mat");
        GameObject root = new GameObject("South Hall Shutters");

        GameObject seal = new GameObject("South Hall Seal");
        seal.transform.SetParent(root.transform, false);
        seal.transform.position = new Vector3(0f, 5f, -24.5f);
        seal.AddComponent<BoxCollider>().size = new Vector3(34f, 10f, 0.6f);

        foreach (float side in new[] { -1f, 1f })
        {
            float center = side * 10.6f;
            GameObject shutter = Block(root.transform, "Dropped Shutter", new Vector3(center, 1.1f, -24.4f), new Vector3(12f, 2.2f, 0.5f), palette.Leaf, false);
            Block(shutter.transform, "Shutter Hazard", new Vector3(0f, 0.4f, 0.6f), new Vector3(1f, 0.15f, 0.3f), palette.Stripe, false);
            Block(shutter.transform, "Shutter Rib", new Vector3(0f, 0f, 0.6f), new Vector3(1f, 0.06f, 0.3f), palette.Accent, false);

            Container(root.transform, new Vector3(side * 8.2f, 1.2f, -21.8f), new Vector3(3.6f, 2.4f, 2.2f), side < 0f ? teal : palette.Accent, palette, side * 12f);
            Container(root.transform, new Vector3(side * 13.5f, 1.2f, -21.5f), new Vector3(2.2f, 2.4f, 3.6f), palette.Housing, palette, -side * 6f);
        }

        Block(root.transform, "South Hall Void Floor", new Vector3(0f, -1.3f, -38f), new Vector3(80f, 0.2f, 30f), darkness, false);
        foreach (float side in new[] { -1f, 1f })
            Block(root.transform, "South Edge Blackout", new Vector3(side * 12.2f, 0.6f, -26.2f), new Vector3(16f, 1.4f, 3.2f), darkness, false);
        Block(root.transform, "South Void Backdrop", new Vector3(0f, 6f, -31f), new Vector3(80f, 16f, 0.2f), darkness, false);

        foreach (Renderer renderer in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (renderer.transform.IsChildOf(root.transform) || renderer.GetComponentInParent<PlayerController>() != null)
                continue;

            Transform top = renderer.transform.root;
            if (top.name != "Tower Environment")
                continue;

            Bounds bounds = renderer.bounds;
            if (bounds.max.z < -24.9f || bounds.center.z < -24.2f || renderer.transform.parent != null && renderer.transform.parent.name == "Underbelly Beyond")
                renderer.enabled = false;
        }

        foreach (FoliageField field in Object.FindObjectsByType<FoliageField>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (field.transform.root.name == "Tower Environment")
                TrimFoliage(field, -24.4f);
        }
    }

    private static void TrimFoliage(FoliageField field, float minZ)
    {
        SerializedObject serialized = new SerializedObject(field);
        foreach (string list in new[] { "grass", "flowers", "bushes", "moss" })
        {
            SerializedProperty points = serialized.FindProperty(list);
            for (int i = points.arraySize - 1; i >= 0; i--)
            {
                if (field.transform.TransformPoint(points.GetArrayElementAtIndex(i).vector4Value).z < minZ)
                    points.DeleteArrayElementAtIndex(i);
            }
        }

        SerializedProperty leaves = serialized.FindProperty("leaves");
        SerializedProperty rotations = serialized.FindProperty("leafRotations");
        SerializedProperty wind = serialized.FindProperty("leafWind");
        for (int i = leaves.arraySize - 1; i >= 0; i--)
        {
            if (field.transform.TransformPoint(leaves.GetArrayElementAtIndex(i).vector4Value).z >= minZ)
                continue;

            leaves.DeleteArrayElementAtIndex(i);
            if (i < rotations.arraySize)
                rotations.DeleteArrayElementAtIndex(i);
            if (i < wind.arraySize)
                wind.DeleteArrayElementAtIndex(i);
        }

        serialized.ApplyModifiedPropertiesWithoutUndo();
        field.Rebuild();
    }

    private static void Container(Transform parent, Vector3 position, Vector3 size, Material shell, Palette palette, float yaw)
    {
        GameObject box = new GameObject("Freight Container");
        box.transform.SetParent(parent, false);
        box.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
        Block(box.transform, "Shell", Vector3.zero, size, shell, true);
        Block(box.transform, "Door Bars", new Vector3(0f, 0f, size.z * 0.5f + 0.03f), new Vector3(size.x * 0.9f, size.y * 0.9f, 0.04f), palette.Housing, false);
        Block(box.transform, "Rust Band", new Vector3(0f, -size.y * 0.42f, 0f), new Vector3(size.x + 0.04f, size.y * 0.12f, size.z + 0.04f), palette.Accent, false);
        Block(box.transform, "Grime", new Vector3(size.x * 0.2f, size.y * 0.1f, size.z * 0.5f + 0.05f), new Vector3(size.x * 0.3f, size.y * 0.5f, 0.03f), palette.Grime, false);
    }

    private static void GuidePath(Transform litParent, float halfSpacing, float y, Palette palette, params Vector3[] points)
    {
        GameObject dead = new GameObject("Dead Guide Strips");

        for (int p = 0; p < points.Length - 1; p++)
        {
            Vector3 from = points[p];
            Vector3 to = points[p + 1];
            Vector3 direction = (to - from).normalized;
            Vector3 across = new Vector3(direction.z, 0f, -direction.x);
            Quaternion facing = Quaternion.LookRotation(direction);
            float length = Vector3.Distance(from, to);

            for (float d = 0f; d <= length; d += 1.6f)
            {
                foreach (float side in new[] { -1f, 1f })
                {
                    Vector3 point = from + direction * d + across * side * halfSpacing + Vector3.up * y;
                    GameObject deadStrip = Block(dead.transform, "Dead Strip", point, new Vector3(0.14f, 0.03f, 0.9f), palette.Dead, false);
                    deadStrip.transform.rotation = facing;
                    GameObject lit = Block(null, "Lit Strip", point + Vector3.up * 0.01f, new Vector3(0.14f, 0.03f, 0.9f), neon, false);
                    lit.transform.rotation = facing;
                    lit.transform.SetParent(litParent, true);
                }
            }
        }
    }

    private static void BreachedBlastDoor(string name, Vector3 basePoint, float width, float height, float outward, Palette palette)
    {
        GameObject breach = new GameObject(name);
        breach.transform.position = basePoint;
        Transform root = breach.transform;

        foreach (float side in new[] { -1f, 1f })
        {
            float x = side * (width * 0.5f + 0.6f);
            Block(root, "Blast Frame", new Vector3(x, height * 0.5f, 0f), new Vector3(1.2f, height, 1.4f), palette.Leaf, false);
            Block(root, "Frame Chevron", new Vector3(x, 0.7f, -outward * 0.72f), new Vector3(1.2f, 1.2f, 0.05f), palette.Stripe, false);
            Block(root, "Frame Stain", new Vector3(x, height * 0.45f, -outward * 0.73f), new Vector3(0.5f, height * 0.6f, 0.04f), palette.Grime, false);
            Block(root, "Dead Lamp", new Vector3(x, height + 0.3f, -outward * 0.8f), new Vector3(0.32f, 0.32f, 0.32f), palette.Dead, false);
        }

        Block(root, "Blast Lintel", new Vector3(0f, height + 0.6f, 0f), new Vector3(width + 2.4f, 1.2f, 1.4f), palette.Leaf, false);
        Block(root, "Lintel Chevron", new Vector3(0f, height + 0.2f, -outward * 0.72f), new Vector3(width + 2.4f, 0.35f, 0.05f), palette.Stripe, false);
        Block(root, "Tunnel Darkness", new Vector3(0f, height * 0.5f, outward * 1.2f), new Vector3(width, height, 0.2f), darkness, false);

        GameObject jammed = Block(root, "Jammed Blast Door", new Vector3(-width * 0.32f, height * 0.5f - 0.1f, outward * 0.3f), new Vector3(width * 0.45f, height, 0.6f), palette.Leaf, false);
        jammed.transform.localRotation = Quaternion.Euler(0f, 0f, 4f);
        Block(jammed.transform, "Door Chevron", new Vector3(0f, -0.42f, -outward * 0.55f), new Vector3(1f, 0.08f, 0.1f), palette.Stripe, false);
        Block(jammed.transform, "Torn Edge", new Vector3(0.5f, 0.1f, -outward * 0.55f), new Vector3(0.06f, 0.6f, 0.12f), palette.Accent, false);

        GameObject fallen = Block(root, "Fallen Blast Door", new Vector3(width * 0.3f, 0.45f, -outward * 1.6f), new Vector3(width * 0.45f, 0.5f, height * 0.7f), palette.Leaf, false);
        fallen.transform.localRotation = Quaternion.Euler(-6f, 18f, 3f);
        Block(fallen.transform, "Fallen Chevron", new Vector3(0f, 0.55f, 0f), new Vector3(1f, 0.1f, 0.2f), palette.Stripe, false);

        for (int i = 0; i < 7; i++)
        {
            float x = (i - 3) * 1.1f + (i % 2 == 0 ? 0.3f : -0.2f);
            GameObject rubble = Block(root, "Debris", new Vector3(x, 0.2f, -outward * (1f + (i % 3) * 0.7f)), new Vector3(0.5f + (i % 3) * 0.25f, 0.35f, 0.45f), i % 2 == 0 ? palette.Housing : palette.Accent, false);
            rubble.transform.localRotation = Quaternion.Euler((i * 23) % 30, (i * 47) % 360, (i * 13) % 25);
        }
    }

    [MenuItem("Tools/Late Bloomers/Build Level 2/Boss Arena")]
    public static void BuildBossArenaMenu()
    {
        if (Confirm(BossArenaScene))
            BuildBossArena();
    }

    public static void BuildBossArena()
    {
        if (!LoadAssets())
            return;

        Palette palette = TowerPalette();
        Material tile = Load<Material>("Assets/Materials/Scenetest2/S2Tile.mat");
        Material tileCracked = Load<Material>("Assets/Materials/Scenetest2/S2TileCracked.mat");
        Material neonFlicker = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Scenetest2/S2NeonFlicker.mat") ?? neon;

        Scene scene = CopyAndStrip(TowerSource, BossArenaScene);
        GameObject environment = scene.GetRootGameObjects().FirstOrDefault(r => r.name == "TestScene2 Factory Underbelly");
        if (environment != null)
        {
            foreach (Transform keep in environment.GetComponentsInChildren<Transform>(true).Where(t => t.name == "Main Camera" || t.name == "Post Process Volume").ToArray())
                keep.SetParent(null, true);
            Object.DestroyImmediate(environment);
        }

        Camera camera = Object.FindAnyObjectByType<Camera>(FindObjectsInactive.Include);
        if (camera != null)
        {
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.005f, 0.008f, 0.012f);
        }

        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = new Color(0.01f, 0.015f, 0.022f);
        RenderSettings.fogStartDistance = 24f;
        RenderSettings.fogEndDistance = 46f;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.08f, 0.1f, 0.14f);

        float radius = 20f;
        float apothem = radius * Mathf.Cos(30f * Mathf.Deg2Rad);
        Mesh hexFloor = HexPrism("Arena Floor", radius + 1f, 0.3f, ArenaFloorUvScale);
        Mesh hexDais = HexPrism("Arena Dais", 6f, 0.25f, 0.25f);
        SaveMeshes(hexFloor, hexDais);

        GameObject arena = new GameObject("Boss Arena");
        MeshObject(arena.transform, "Arena Floor", hexFloor, tile, new Vector3(0f, -0.3f, 0f), true);
        MeshObject(arena.transform, "Arena Dais", hexDais, metal, Vector3.zero, true);

        for (int i = 0; i < 6; i++)
        {
            float angle = (60f * i + 30f) * Mathf.Deg2Rad;
            Vector3 mid = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
            float yaw = 90f - (60f * i + 30f);
            bool gateWall = i == 1 || i == 4;
            ArenaWall(arena.transform, "Wall " + (i + 1), mid * (apothem + 0.5f), yaw, radius, gateWall, i == 2 ? neonDead : (i == 5 ? neonFlicker : neon), palette, i == 5);

            float cornerAngle = 60f * i * Mathf.Deg2Rad;
            Vector3 corner = new Vector3(Mathf.Cos(cornerAngle), 0f, Mathf.Sin(cornerAngle)) * (radius - 1.2f);
            CornerPylon(arena.transform, "Corner Pylon " + (i + 1), corner, i != 3, palette);
        }

        for (int i = 0; i < 6; i++)
        {
            float a0 = 60f * i * Mathf.Deg2Rad;
            float a1 = 60f * (i + 1) * Mathf.Deg2Rad;
            foreach (float ring in new[] { 5.6f, 3.2f })
            {
                Vector3 p0 = new Vector3(Mathf.Cos(a0), 0f, Mathf.Sin(a0)) * ring;
                Vector3 p1 = new Vector3(Mathf.Cos(a1), 0f, Mathf.Sin(a1)) * ring;
                Material ringMaterial = ring < 4f && i == 2 ? neonDead : neon;
                GameObject strip = Block(arena.transform, "Dais Ring", (p0 + p1) * 0.5f + Vector3.up * 0.27f, new Vector3(0.18f, 0.04f, Vector3.Distance(p0, p1)), ringMaterial, false);
                strip.transform.rotation = Quaternion.LookRotation(p1 - p0);
            }
        }

        GameObject bossSpawn = new GameObject("BossSpawn");
        bossSpawn.transform.position = new Vector3(0f, 0.25f, 0f);

        BuildArenaDisrepair(arena.transform, tileCracked, palette);

        Spawn("Spawn From Tower", "FromTower", new Vector3(0f, PlayerHeight, -(apothem - 8.5f)));
        PlacePlayer(new Vector3(0f, PlayerHeight, -(apothem - 8.5f)), 0f);
        ArrivalLift("Arrival Lift Cage", new Vector3(0f, 0f, -(apothem - 0.7f)), 0f, 8f, 6f, 0.8f, palette);

        GameObject exit;
        StageGate door = FreightLift("Arena Exit Lift", new Vector3(0f, 0f, apothem - 0.7f), 180f, 8f, 6f, 0.8f, palette, true, FinaleScene, "FromTower", out exit);
        exit.GetComponent<AreaExit>().EditorSetFinishesRun(true);
        door.gameObject.AddComponent<BossGate>().EditorSetup(door, exit, false);

        ArenaLighting();
        ArenaVoid(apothem);
        FinishBossArena(arena.transform, radius, apothem);

        Director(new StageDirector[0], string.Empty, string.Empty, null);
        Save(scene, BossArenaScene, TowerScene);
    }

    private const float ArenaFloorUvScale = 0.5f;
    private const float ArenaCeilingHeight = 19.5f;

    private static void FinishBossArena(Transform arena, float radius, float apothem)
    {
        Material tileGrey = ArenaTileMaterial("ArenaTileGrey", "Assets/Materials/Tower/TowerTileGrey.mat", false);
        Material crackedGrey = ArenaTileMaterial("ArenaTileCrackedGrey", "Assets/Materials/Tower/TowerTileCrackedGrey.mat", true);
        foreach (Renderer renderer in arena.GetComponentsInChildren<Renderer>(true))
        {
            if (renderer.name == "Arena Floor" && tileGrey != null)
                renderer.sharedMaterial = tileGrey;
            else if ((renderer.name == "Cracked Panel" || renderer.name == "Lifted Panel") && crackedGrey != null)
                renderer.sharedMaterial = crackedGrey;
        }

        for (int i = 0; i < 6; i++)
        {
            Transform wall = arena.Find("Wall " + (i + 1));
            if (wall != null)
                ArenaUpperWall(wall, radius, i >= 3);
        }

        ArenaCeiling(arena, radius);
        ArenaSeams(arena, radius + 0.6f);

        GameObject arrival = GameObject.Find("Arrival Lift Cage");
        if (arrival != null)
        {
            foreach (Transform part in arrival.GetComponentsInChildren<Transform>(true).Where(t => t.name == "Motor Housing" || t.name == "Motor Rust").ToArray())
                Object.DestroyImmediate(part.gameObject);
        }

        Material fog = EdgeFogMaterial("EdgeFogArena", new Color(0.05f, 0.07f, 0.09f, 1f));
        for (int i = 3; i < 6; i++)
        {
            float degrees = 60f * i + 30f;
            Vector3 mid = new Vector3(Mathf.Cos(degrees * Mathf.Deg2Rad), 0f, Mathf.Sin(degrees * Mathf.Deg2Rad));
            EdgeFog("Arena Edge Fog " + (i + 1), mid * (apothem + 1.05f), 270f - degrees, radius + 6f, 9.5f, fog);
        }
    }

    private static Material ArenaTileMaterial(string name, string sourcePath, bool keepTexture)
    {
        string path = "Assets/Materials/BossArena/" + name + ".mat";
        Material source = AssetDatabase.LoadAssetAtPath<Material>(sourcePath);
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(source);
            AssetDatabase.CreateAsset(material, path);
        }

        material.CopyPropertiesFromMaterial(source);
        if (!keepTexture && material.HasProperty("_MainTex"))
            material.SetTexture("_MainTex", null);
        if (material.HasProperty("_Color"))
            material.SetColor("_Color", keepTexture ? ArenaFloorCrackedGrey : ArenaFloorGrey);
        if (material.HasProperty("_Glossiness"))
            material.SetFloat("_Glossiness", FloorSmoothness);
        if (material.HasProperty("_Metallic"))
            material.SetFloat("_Metallic", 0f);
        EditorUtility.SetDirty(material);
        AssetDatabase.SaveAssets();
        return material;
    }

    private static void ArenaSeams(Transform arena, float radius)
    {
        const float Spacing = 2f;
        GameObject root = new GameObject("Floor Seams");
        root.transform.SetParent(arena, false);
        float root3 = Mathf.Sqrt(3f);

        for (float offset = -radius + Spacing * 0.5f; offset < radius; offset += Spacing)
        {
            float along = Mathf.Min(radius * root3 * 0.5f, root3 * (radius - Mathf.Abs(offset)));
            if (along > 0.2f)
                Block(root.transform, "Floor Seam", new Vector3(offset, 0.006f, 0f), new Vector3(0.06f, 0.012f, along * 2f), darkness, false).GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            float across = radius - Mathf.Abs(offset) / root3;
            if (Mathf.Abs(offset) < radius * root3 * 0.5f && across > 0.2f)
                Block(root.transform, "Floor Seam", new Vector3(0f, 0.006f, offset), new Vector3(across * 2f, 0.012f, 0.06f), darkness, false).GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
    }

    private static void ArenaUpperWall(Transform wall, float length, bool cameraSide)
    {
        const float Bottom = 7.3f;
        float height = ArenaCeilingHeight - Bottom;
        float span = length + 2.2f;
        float middle = Bottom + height * 0.5f;

        if (cameraSide)
        {
            GameObject inner = GameObject.CreatePrimitive(PrimitiveType.Quad);
            inner.name = "Upper Wall Inner Face";
            Object.DestroyImmediate(inner.GetComponent<Collider>());
            inner.transform.SetParent(wall, false);
            inner.transform.localPosition = new Vector3(0f, middle, -0.5f);
            inner.transform.localScale = new Vector3(span, height, 1f);
            MeshRenderer face = inner.GetComponent<MeshRenderer>();
            face.sharedMaterial = panel;
            face.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return;
        }

        List<GameObject> parts = new List<GameObject>
        {
            Block(wall, "Upper Wall Panel", new Vector3(0f, middle, 0f), new Vector3(span, height, 1f), panel, false),
            Block(wall, "Upper Wall Band", new Vector3(0f, 12.4f, -0.52f), new Vector3(span, 0.3f, 0.05f), trim, false),
            Block(wall, "Upper Wall Trim", new Vector3(0f, ArenaCeilingHeight - 0.7f, -0.53f), new Vector3(span - 0.6f, 0.08f, 0.05f), neon, false),
            Block(wall, "Ceiling Lip", new Vector3(0f, ArenaCeilingHeight - 0.25f, -0.4f), new Vector3(span, 0.5f, 1.4f), trim, false),
        };

        for (float rib = -span * 0.5f + 1.5f; rib < span * 0.5f; rib += 3f)
            parts.Add(Block(wall, "Upper Wall Rib", new Vector3(rib, middle, -0.6f), new Vector3(0.25f, height, 0.2f), metal, false));

        foreach (GameObject part in parts)
            part.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    private static void ArenaCeiling(Transform arena, float radius)
    {
        GameObject root = new GameObject("Arena Ceiling");
        root.transform.SetParent(arena, false);
        List<GameObject> parts = new List<GameObject>
        {
            Block(root.transform, "Ceiling Slab", new Vector3(0f, ArenaCeilingHeight + 0.2f, 0f), new Vector3(radius * 2.4f, 0.4f, radius * 2.4f), panel, false),
        };

        for (float offset = -radius; offset <= radius; offset += 4f)
        {
            parts.Add(Block(root.transform, "Ceiling Beam", new Vector3(offset, ArenaCeilingHeight - 0.15f, 0f), new Vector3(0.3f, 0.3f, radius * 2.2f), metal, false));
            parts.Add(Block(root.transform, "Ceiling Beam", new Vector3(0f, ArenaCeilingHeight - 0.15f, offset), new Vector3(radius * 2.2f, 0.3f, 0.3f), metal, false));
        }

        foreach (Vector3 fixture in new[] { new Vector3(-8f, 0f, 6f), new Vector3(8f, 0f, 6f), new Vector3(-8f, 0f, -6f), new Vector3(8f, 0f, -6f) })
        {
            parts.Add(Block(root.transform, "Dead Light Fixture", fixture + Vector3.up * (ArenaCeilingHeight - 0.45f), new Vector3(2.4f, 0.3f, 0.8f), metal, false));
            parts.Add(Block(root.transform, "Dead Light Lens", fixture + Vector3.up * (ArenaCeilingHeight - 0.62f), new Vector3(2.1f, 0.04f, 0.55f), neonDead, false));
        }

        parts.Add(Block(root.transform, "Ceiling Trim", new Vector3(0f, ArenaCeilingHeight - 0.32f, 0f), new Vector3(0.12f, 0.04f, 12f), neon, false));
        parts.Add(Block(root.transform, "Ceiling Trim", new Vector3(0f, ArenaCeilingHeight - 0.32f, 0f), new Vector3(12f, 0.04f, 0.12f), neon, false));

        foreach (GameObject part in parts)
            part.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    private static Mesh HexPrism(string name, float radius, float height, float uvScale)
    {
        List<Vector3> vertices = new List<Vector3>();
        List<int> triangles = new List<int>();

        vertices.Add(new Vector3(0f, height, 0f));
        for (int i = 0; i < 6; i++)
        {
            float angle = 60f * i * Mathf.Deg2Rad;
            vertices.Add(new Vector3(Mathf.Cos(angle) * radius, height, Mathf.Sin(angle) * radius));
        }

        for (int i = 0; i < 6; i++)
        {
            triangles.Add(0);
            triangles.Add(1 + (i + 1) % 6);
            triangles.Add(1 + i);
        }

        for (int i = 0; i < 6; i++)
        {
            float a0 = 60f * i * Mathf.Deg2Rad;
            float a1 = 60f * (i + 1) * Mathf.Deg2Rad;
            int start = vertices.Count;
            vertices.Add(new Vector3(Mathf.Cos(a0) * radius, height, Mathf.Sin(a0) * radius));
            vertices.Add(new Vector3(Mathf.Cos(a1) * radius, height, Mathf.Sin(a1) * radius));
            vertices.Add(new Vector3(Mathf.Cos(a1) * radius, 0f, Mathf.Sin(a1) * radius));
            vertices.Add(new Vector3(Mathf.Cos(a0) * radius, 0f, Mathf.Sin(a0) * radius));
            triangles.AddRange(new[] { start, start + 1, start + 2, start, start + 2, start + 3 });
        }

        Mesh mesh = new Mesh { name = name };
        mesh.SetVertices(vertices);
        mesh.SetTriangles(triangles, 0);
        Vector2[] uv = vertices.Select(v => new Vector2(v.x * uvScale, v.z * uvScale + v.y * uvScale)).ToArray();
        mesh.uv = uv;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    private static void SaveMeshes(params Mesh[] meshes)
    {
        const string Folder = "Assets/Materials/BossArena";
        if (!AssetDatabase.IsValidFolder(Folder))
            AssetDatabase.CreateFolder("Assets/Materials", "BossArena");

        string path = Folder + "/BossArenaMeshes.asset";
        AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(meshes[0], path);
        for (int i = 1; i < meshes.Length; i++)
            AssetDatabase.AddObjectToAsset(meshes[i], path);
        AssetDatabase.SaveAssets();
    }

    private static void MeshObject(Transform parent, string name, Mesh mesh, Material material, Vector3 position, bool solid)
    {
        GameObject shape = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
        shape.transform.SetParent(parent, false);
        shape.transform.position = position;
        shape.GetComponent<MeshFilter>().sharedMesh = mesh;
        shape.GetComponent<MeshRenderer>().sharedMaterial = material;
        if (solid)
            shape.AddComponent<MeshCollider>().sharedMesh = mesh;
    }

    private static void ArenaWall(Transform parent, string name, Vector3 center, float yaw, float length, bool gateOpening, Material baseNeon, Palette palette, bool flicker)
    {
        GameObject wall = new GameObject(name);
        wall.transform.SetParent(parent, false);
        wall.transform.SetPositionAndRotation(center, Quaternion.Euler(0f, yaw, 0f));
        Transform root = wall.transform;
        float height = 7f;
        float half = length * 0.5f + 0.6f;
        float gap = gateOpening ? 5.3f : 0f;

        foreach (float side in gateOpening ? new[] { -1f, 1f } : new[] { 0f })
        {
            float from = gateOpening ? gap : -half;
            float to = half;
            float segment = to - from;
            float x = gateOpening ? side * (from + segment * 0.5f) : 0f;

            Block(root, "Wall Panel", new Vector3(x, height * 0.5f, 0f), new Vector3(segment, height, 1f), panel, true);
            Block(root, "Wall Cap", new Vector3(x, height + 0.15f, 0f), new Vector3(segment, 0.3f, 1.3f), trim, false);
            Block(root, "Wall Band", new Vector3(x, height * 0.62f, -0.52f), new Vector3(segment, 0.25f, 0.05f), trim, false);
            GameObject seam = Block(root, "Base Neon Seam", new Vector3(x, 0.18f, -0.53f), new Vector3(segment - 0.4f, 0.1f, 0.05f), baseNeon, false);
            if (flicker)
            {
                FlickerLamp lamp = seam.AddComponent<FlickerLamp>();
                lamp.TargetRenderer = seam.GetComponent<Renderer>();
                lamp.EmissionColor = new Color(0.4f, 2.4f, 2.6f);
                lamp.Period = 0.9f;
            }

            Block(root, "Wall Hazard", new Vector3(x, 0.6f, -0.52f), new Vector3(segment, 0.4f, 0.04f), hazard, false);
            for (float rib = -segment * 0.5f + 1.5f; rib < segment * 0.5f; rib += 3f)
                Block(root, "Wall Rib", new Vector3(x + rib, height * 0.5f, -0.6f), new Vector3(0.25f, height - 0.6f, 0.2f), metal, false);
            Block(root, "Wall Grime", new Vector3(x + segment * 0.15f, height * 0.35f, -0.54f), new Vector3(segment * 0.25f, height * 0.4f, 0.03f), rust, false);
        }
    }

    private static void CornerPylon(Transform parent, string name, Vector3 position, bool powered, Palette palette)
    {
        GameObject pylon = new GameObject(name);
        pylon.transform.SetParent(parent, false);
        pylon.transform.position = position;
        Transform root = pylon.transform;

        GameObject body = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        body.name = "Emitter Column";
        body.transform.SetParent(root, false);
        body.transform.localPosition = new Vector3(0f, 4.5f, 0f);
        body.transform.localScale = new Vector3(1.6f, 4.5f, 1.6f);
        body.GetComponent<Renderer>().sharedMaterial = metal;

        for (int band = 0; band < 3; band++)
        {
            GameObject ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            ring.name = "Emitter Band";
            ring.transform.SetParent(root, false);
            ring.transform.localPosition = new Vector3(0f, 2.5f + band * 2.6f, 0f);
            ring.transform.localScale = new Vector3(1.7f, 0.08f, 1.7f);
            ring.GetComponent<Renderer>().sharedMaterial = powered ? neon : neonDead;
            Object.DestroyImmediate(ring.GetComponent<Collider>());
        }

        Block(root, "Emitter Cap", new Vector3(0f, 9.2f, 0f), new Vector3(2f, 0.4f, 2f), trim, false);
        Block(root, "Base Plinth", new Vector3(0f, 0.3f, 0f), new Vector3(2.4f, 0.6f, 2.4f), palette.Housing, false);

        if (!powered)
        {
            Block(root, "Scorched Plinth", new Vector3(0f, 0.62f, 0f), new Vector3(2.45f, 0.04f, 2.45f), darkness, false);
            return;
        }

        Light glow = new GameObject("Emitter Light").AddComponent<Light>();
        glow.transform.SetParent(root, false);
        glow.transform.localPosition = new Vector3(0f, 5f, 0f);
        glow.type = LightType.Point;
        glow.color = new Color(0.35f, 0.95f, 1f);
        glow.intensity = 1.4f;
        glow.range = 8f;
    }

    private static void BuildArenaDisrepair(Transform parent, Material tileCracked, Palette palette)
    {
        GameObject root = new GameObject("Disrepair");
        root.transform.SetParent(parent, false);

        Vector3[] cracked = { new Vector3(-9f, 0f, 4f), new Vector3(10f, 0f, -6f), new Vector3(-4f, 0f, -10f), new Vector3(7f, 0f, 9f) };
        for (int i = 0; i < cracked.Length; i++)
        {
            GameObject plate = Block(root.transform, "Cracked Panel", cracked[i] + Vector3.up * 0.01f, new Vector3(2.4f, 0.02f, 2.4f), tileCracked, false);
            plate.transform.rotation = Quaternion.Euler(0f, i * 17f, 0f);
        }

        Vector3[] missing = { new Vector3(12f, 0f, 3f), new Vector3(-12.5f, 0f, -4f) };
        foreach (Vector3 hole in missing)
        {
            Block(root.transform, "Missing Panel", hole + Vector3.up * 0.015f, new Vector3(2.2f, 0.02f, 2.2f), darkness, false);
            Block(root.transform, "Lifted Panel", hole + new Vector3(1.6f, 0.15f, 0.4f), new Vector3(2.2f, 0.08f, 2.2f), tileCracked, false).transform.rotation = Quaternion.Euler(14f, 25f, 6f);
        }

        for (int i = 0; i < 6; i++)
        {
            float angle = (60f * i + 10f) * Mathf.Deg2Rad;
            Vector3 point = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * 14.5f;
            Block(root.transform, "Rust Stain", point + Vector3.up * 0.012f, new Vector3(1.6f, 0.02f, 0.9f), rust, false).transform.rotation = Quaternion.Euler(0f, i * 31f, 0f);
        }

        HangingCable(root.transform, new Vector3(-13f, 7f, 9.5f), new Vector3(-6f, 7f, 15.5f), 2.6f, palette.Accent);
        HangingCable(root.transform, new Vector3(14f, 7f, -7f), new Vector3(9f, 7f, -14.5f), 1.8f, metal);

        GameObject dust = new GameObject("Arena Dust");
        dust.transform.SetParent(root.transform, false);
        dust.transform.position = new Vector3(0f, 3f, 0f);
        DustMotes motes = dust.AddComponent<DustMotes>();
        motes.AreaSize = new Vector3(30f, 6f, 30f);
        motes.Color = new Color(0.7f, 0.95f, 1f, 0.35f);
    }

    private static void HangingCable(Transform parent, Vector3 from, Vector3 to, float sag, Material material)
    {
        Vector3 previous = from;
        for (int s = 1; s <= 6; s++)
        {
            float t = s / 6f;
            Vector3 point = Vector3.Lerp(from, to, t) + Vector3.down * (sag * 4f * t * (1f - t));
            GameObject cable = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            cable.name = "Hanging Cable";
            cable.transform.SetParent(parent, false);
            cable.transform.position = (previous + point) * 0.5f;
            cable.transform.rotation = Quaternion.LookRotation(point - previous) * Quaternion.Euler(90f, 0f, 0f);
            cable.transform.localScale = new Vector3(0.1f, Vector3.Distance(previous, point) * 0.52f, 0.1f);
            cable.GetComponent<Renderer>().sharedMaterial = material;
            Object.DestroyImmediate(cable.GetComponent<Collider>());
            previous = point;
        }
    }

    private static void ArenaLighting()
    {
        GameObject lights = new GameObject("Arena Lighting");

        Light key = new GameObject("Cool Key").AddComponent<Light>();
        key.transform.SetParent(lights.transform, false);
        key.transform.rotation = Quaternion.Euler(55f, 25f, 0f);
        key.type = LightType.Directional;
        key.color = new Color(0.6f, 0.75f, 0.95f);
        key.intensity = 0.35f;
        key.shadows = LightShadows.Soft;

        Light centre = new GameObject("Centre Light").AddComponent<Light>();
        centre.transform.SetParent(lights.transform, false);
        centre.transform.SetPositionAndRotation(new Vector3(0f, 18f, 0f), Quaternion.Euler(90f, 0f, 0f));
        centre.type = LightType.Spot;
        centre.color = new Color(0.75f, 0.95f, 1f);
        centre.intensity = 5f;
        centre.range = 30f;
        centre.spotAngle = 75f;

        Light dais = new GameObject("Dais Glow").AddComponent<Light>();
        dais.transform.SetParent(lights.transform, false);
        dais.transform.position = new Vector3(0f, 1.5f, 0f);
        dais.type = LightType.Point;
        dais.color = new Color(0.35f, 0.95f, 1f);
        dais.intensity = 2f;
        dais.range = 9f;
    }

    private static void ArenaVoid(float apothem)
    {
        GameObject root = new GameObject("Arena Void");
        Block(root.transform, "Void Floor", new Vector3(0f, -0.6f, 0f), new Vector3(220f, 0.2f, 220f), darkness, false);

        for (int i = 0; i < 6; i++)
        {
            float angle = (60f * i + 30f) * Mathf.Deg2Rad;
            Vector3 mid = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
            GameObject curtain = Block(root.transform, "Void Curtain", mid * (apothem + 9f) + Vector3.up * 8f, new Vector3(40f, 18f, 0.2f), darkness, false);
            curtain.transform.rotation = Quaternion.Euler(0f, 90f - (60f * i + 30f), 0f);
        }
    }

    private static bool LoadAssets()
    {
        melee = Load<GameObject>("Assets/Prefab/MeleeEnemy.prefab");
        ranged = Load<GameObject>("Assets/Prefab/RangedEnemy.prefab");
        controller = Load<GameObject>("Assets/Prefab/ControllerEnemy (1).prefab");

        const string Factory = "Assets/Materials/Scenetest2/";
        panel = Load<Material>(Factory + "S2Panel.mat");
        metal = Load<Material>(Factory + "S2Metal.mat");
        rust = Load<Material>(Factory + "S2Rust.mat");
        trim = Load<Material>(Factory + "S2Trim.mat");
        hazard = Load<Material>(Factory + "S2Hazard.mat");
        neonDead = Load<Material>(Factory + "S2NeonDead.mat");
        warningLamp = AssetDatabase.LoadAssetAtPath<Material>(Factory + "S2WarningLamp.mat") ?? Load<Material>(Factory + "S2Neon.mat");
        neon = Load<Material>(Factory + "S2Neon.mat");
        darkness = Load<Material>(Factory + "S2Darkness.mat");

        Object[] required = { melee, ranged, controller, panel, metal, rust, trim, hazard, neonDead, warningLamp };
        return required.All(o => o != null);
    }

    private static T Load<T>(string path) where T : Object
    {
        T asset = AssetDatabase.LoadAssetAtPath<T>(path);
        if (asset == null)
            Debug.LogError("Level2Builder could not find " + path);
        return asset;
    }

    private static Scene CopyAndStrip(string source, string target)
    {
        if (!AssetDatabase.IsValidFolder(LevelFolder))
            AssetDatabase.CreateFolder("Assets/Scenes", "Level1Tutorial");

        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(target) != null)
        {
            System.IO.File.Copy(source, target, true);
            AssetDatabase.ImportAsset(target, ImportAssetOptions.ForceUpdate);
        }
        else
        {
            AssetDatabase.CopyAsset(source, target);
        }

        Scene scene = EditorSceneManager.OpenScene(target, OpenSceneMode.Single);

        foreach (GameObject root in scene.GetRootGameObjects())
        {
            if (root.GetComponentInChildren<CombatArena>(true) != null && root.GetComponentInChildren<PlayerController>(true) == null)
                Object.DestroyImmediate(root);
        }

        foreach (TowerDemoCamera demo in Object.FindObjectsByType<TowerDemoCamera>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            Object.DestroyImmediate(demo);

        return scene;
    }

    private static void PlacePlayer(Vector3 position, float yaw)
    {
        PlayerController player = Object.FindAnyObjectByType<PlayerController>(FindObjectsInactive.Include);
        if (player != null)
            player.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
    }

    private static void Spawn(string name, string id, Vector3 position)
    {
        GameObject spawn = new GameObject(name);
        spawn.transform.position = position;
        AreaSpawn areaSpawn = spawn.AddComponent<AreaSpawn>();
        SerializedObject serialized = new SerializedObject(areaSpawn);
        serialized.FindProperty("spawnId").stringValue = id;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    private static StageGate ShutterGate(string name, float z, float width, float height, bool tall)
    {
        GameObject gateObject = new GameObject(name);
        gateObject.transform.position = new Vector3(0f, 0f, z);
        Transform root = gateObject.transform;

        GameObject shutter = Block(root, "Shutter", new Vector3(0f, height * 0.5f, 0f), new Vector3(width, height, 0.5f), panel, true);
        for (float y = 0.15f; y < 1f; y += tall ? 0.2f : 0.25f)
            Block(shutter.transform, "Shutter Rib", new Vector3(0f, y - 0.5f, -0.6f), new Vector3(1f, 0.02f, 0.3f), rust, false);
        Block(shutter.transform, "Shutter Hazard", new Vector3(0f, -0.45f, -0.6f), new Vector3(1f, 0.08f, 0.3f), hazard, false);
        Block(shutter.transform, "Shutter Hazard Back", new Vector3(0f, -0.45f, 0.6f), new Vector3(1f, 0.08f, 0.3f), hazard, false);

        foreach (float side in new[] { -1f, 1f })
        {
            WarningLamp(root, "Shutter Lamp", new Vector3(side * (width * 0.5f - 1.5f), height + 0.4f, -0.5f));
            Block(root, "Shutter Track", new Vector3(side * (width * 0.5f - 0.2f), height * 0.5f, 0f), new Vector3(0.4f, height, 0.8f), trim, false);
        }

        GameObject blocker = new GameObject("Shutter Blocker");
        blocker.transform.SetParent(root, false);
        blocker.transform.localPosition = new Vector3(0f, height * 0.5f, 0f);
        blocker.AddComponent<BoxCollider>().size = new Vector3(width, height, 1f);

        GameObject seal = Block(root, "Seal", new Vector3(0f, 1.25f, 0f), new Vector3(width, 2.5f, 0.6f), metal, true);
        Block(seal.transform, "Seal Hazard", new Vector3(0f, 0.4f, 0f), new Vector3(1.01f, 0.15f, 1.05f), hazard, false);
        seal.SetActive(false);

        StageGate gate = gateObject.AddComponent<StageGate>();
        gate.EditorSetup(new Transform[0], new[] { blocker }, seal);
        gate.EditorSetupDoors(new[] { shutter.transform }, new[] { new Vector3(0f, height + 0.5f, 0f) }, 2.5f);

        SerializedObject serializedGate = new SerializedObject(gate);
        serializedGate.FindProperty("burnDuration").floatValue = 0.5f;
        serializedGate.ApplyModifiedPropertiesWithoutUndo();
        return gate;
    }

    private static StageDirector Stage(string title, string description, float zMin, float zMax, float respawnZ, float respawnYaw, StageGate entry, StageGate exit, StageWave[] waves)
    {
        GameObject stageObject = new GameObject(title);
        stageObject.layer = LayerMask.NameToLayer("Ignore Raycast");

        BoxCollider trigger = stageObject.AddComponent<BoxCollider>();
        trigger.isTrigger = true;
        trigger.center = new Vector3(0f, 2f, (zMin + zMax) * 0.5f);
        trigger.size = new Vector3(40f, 4f, zMax - zMin);

        GameObject respawn = new GameObject("Respawn Point");
        respawn.transform.SetParent(stageObject.transform, false);
        respawn.transform.SetPositionAndRotation(new Vector3(0f, PlayerHeight, respawnZ), Quaternion.Euler(0f, respawnYaw, 0f));

        StageDirector stage = stageObject.AddComponent<StageDirector>();
        stage.EditorSetup(title, description, waves, entry, exit, respawn.transform);
        return stage;
    }

    private static GameObject ExitTrigger(string name, Vector3 position, Vector3 size, string scene, string spawnId, string fallback)
    {
        GameObject exit = new GameObject(name);
        exit.layer = LayerMask.NameToLayer("Ignore Raycast");
        exit.transform.position = position;
        BoxCollider trigger = exit.AddComponent<BoxCollider>();
        trigger.isTrigger = true;
        trigger.size = size;

        AreaExit areaExit = exit.AddComponent<AreaExit>();
        areaExit.EditorSetup(scene, spawnId, fallback);
        return exit;
    }

    private static void ExitMarker(Transform parent, Vector3 position, float width)
    {
        GameObject marker = new GameObject("Exit Marker");
        marker.transform.SetParent(parent, true);
        marker.transform.position = position;
        Block(marker.transform, "Exit Plate", new Vector3(0f, 0.03f, 0f), new Vector3(width, 0.04f, 2.5f), neonDead, false);
        Block(marker.transform, "Exit Hazard", new Vector3(0f, 0.06f, 1.4f), new Vector3(width, 0.04f, 0.3f), hazard, false);
        WarningLamp(marker.transform, "Exit Lamp", new Vector3(-width * 0.5f - 0.5f, 0.4f, 0f));
        WarningLamp(marker.transform, "Exit Lamp", new Vector3(width * 0.5f + 0.5f, 0.4f, 0f));
    }

    private static void Director(StageDirector[] stages, string title, string description, GameObject exit)
    {
        GameObject navigationObject = new GameObject("Navigation");
        NavMeshSurface surface = navigationObject.AddComponent<NavMeshSurface>();
        surface.collectObjects = CollectObjects.All;
        surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
        surface.layerMask = LayerMask.GetMask("Default", "Environment");

        GameObject directorObject = new GameObject("Level Director");
        LevelDirector director = directorObject.AddComponent<LevelDirector>();
        director.EditorSetup(stages, null, surface);
        director.EditorSetupFinish(title, description, exit);
    }

    private static void Save(Scene scene, string path, string after)
    {
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AddToBuildSettings(path, after);
        Debug.Log("Level2Builder built " + path);
    }

    private static void PointBattlefieldAtUnderbelly()
    {
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(BattlefieldScene) == null)
            return;

        Scene battlefield = EditorSceneManager.OpenScene(BattlefieldScene, OpenSceneMode.Single);
        foreach (AreaExit exit in Object.FindObjectsByType<AreaExit>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            SerializedObject serialized = new SerializedObject(exit);
            if (serialized.FindProperty("spawnId").stringValue == "FromBattlefield")
                exit.EditorSetup(UnderbellyScene, "FromBattlefield", MenuScene);
        }

        EditorSceneManager.MarkSceneDirty(battlefield);
        EditorSceneManager.SaveScene(battlefield);
    }

    private static void Verify(string path, Vector3 from, Vector3 to)
    {
        Scene scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);

        foreach (StageGate gate in Object.FindObjectsByType<StageGate>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            gate.gameObject.SetActive(false);

        PlayerController player = Object.FindAnyObjectByType<PlayerController>(FindObjectsInactive.Include);
        if (player != null)
            player.gameObject.SetActive(false);

        NavMesh.RemoveAllNavMeshData();
        NavMeshSurface surface = Object.FindAnyObjectByType<NavMeshSurface>();
        surface.BuildNavMesh();

        bool startFound = NavMesh.SamplePosition(from, out NavMeshHit start, 2f, NavMesh.AllAreas);
        bool endFound = NavMesh.SamplePosition(to, out NavMeshHit end, 2f, NavMesh.AllAreas);
        NavMeshPath navPath = new NavMeshPath();
        bool complete = startFound && endFound && NavMesh.CalculatePath(start.position, end.position, NavMesh.AllAreas, navPath) && navPath.status == NavMeshPathStatus.PathComplete;

        Debug.Log($"LEVEL2CHECK {path} start={startFound}:{start.position} end={endFound}:{end.position} pathComplete={complete}");

        NavMesh.RemoveAllNavMeshData();
        EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
    }

    private static void AddToBuildSettings(string path, string after)
    {
        List<EditorBuildSettingsScene> scenes = EditorBuildSettings.scenes.ToList();
        scenes.RemoveAll(s => s.path == path);

        int afterIndex = scenes.FindIndex(s => s.path == after);
        scenes.Insert(afterIndex >= 0 ? afterIndex + 1 : scenes.Count, new EditorBuildSettingsScene(path, true));
        EditorBuildSettings.scenes = scenes.ToArray();
        AssetDatabase.SaveAssets();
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

    private static void WarningLamp(Transform parent, string name, Vector3 localPosition)
    {
        GameObject lamp = Block(parent, name, localPosition, new Vector3(0.35f, 0.35f, 0.35f), warningLamp, false);

        FlickerLamp flicker = lamp.AddComponent<FlickerLamp>();
        flicker.TargetRenderer = lamp.GetComponent<Renderer>();
        flicker.EmissionColor = new Color(3f, 0.35f, 0.1f);

        GameObject lightObject = new GameObject("Lamp Light");
        lightObject.transform.SetParent(lamp.transform, false);
        Light glow = lightObject.AddComponent<Light>();
        glow.type = LightType.Point;
        glow.color = new Color(1f, 0.3f, 0.12f);
        glow.intensity = 1.5f;
        glow.range = 5f;
    }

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

    private static StageWave Wave(int startWhenRemaining, float delay, params Spot[] spots)
    {
        return new StageWave
        {
            startWhenRemaining = startWhenRemaining,
            delay = delay,
            spawns = spots.Select(s => new EnemySpawn(s.Prefab, new Vector3(s.X, EnemyHeight, s.Z))).ToArray(),
        };
    }
}

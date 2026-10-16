using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Makes the scenery test scenes playable: copies the Player from Area2, swaps the demo fly-through
// camera for the gameplay follow camera, and adds a CombatArena that spawns enemy waves.
public static class TestArenaSetup
{
    private const string SourceScene = "Assets/Scenes/Level1Tutorial/Area2.unity";

    private static readonly string[] TargetScenes =
    {
        "Assets/Scenes/Level1Tutorial/Scenetest2.unity",
        "Assets/Scenes/Level1Tutorial/TestSceneTower.unity",
    };

    [MenuItem("Tools/Film Mode/Make Test Scenes Fightable")]
    private static void MakeFightable()
    {
        if (EditorApplication.isPlaying)
        {
            Debug.LogError("Exit Play mode first.");
            return;
        }

        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;

        string previousScene = SceneManager.GetActiveScene().path;

        Scene source = EditorSceneManager.OpenScene(SourceScene, OpenSceneMode.Single);
        PlayerController sourcePlayer = source.GetRootGameObjects()
            .Select(root => root.GetComponentInChildren<PlayerController>(true))
            .FirstOrDefault(found => found != null);

        if (sourcePlayer == null)
        {
            Debug.LogError($"No PlayerController found in {SourceScene}.");
            return;
        }

        foreach (string path in TargetScenes)
        {
            Scene target = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
            SetUpScene(target, sourcePlayer.gameObject);
            EditorSceneManager.SaveScene(target);
            EditorSceneManager.CloseScene(target, true);
            Debug.Log($"Made {path} fightable.");
        }

        if (!string.IsNullOrEmpty(previousScene))
            EditorSceneManager.OpenScene(previousScene, OpenSceneMode.Single);
    }

    private static void SetUpScene(Scene scene, GameObject sourcePlayer)
    {
        GameObject[] roots = scene.GetRootGameObjects();
        if (roots.Any(root => root.GetComponentInChildren<CombatArena>(true) != null))
        {
            Debug.Log($"{scene.name} already has a CombatArena, skipping.");
            return;
        }

        Vector3 spawn = FindFloorCentre(roots);

        // Instantiate straight into the target so Area2 is never touched.
        SceneManager.SetActiveScene(scene);
        GameObject player = Object.Instantiate(sourcePlayer);
        player.name = "Player";
        player.transform.SetPositionAndRotation(spawn, Quaternion.identity);
        ClearExternalReferences(player);
        EquipSword(player);

        SetUpCamera(roots, player.transform, spawn);

        GameObject arenaObject = new GameObject("Combat Arena");
        SceneManager.MoveGameObjectToScene(arenaObject, scene);
        CombatArena arena = arenaObject.AddComponent<CombatArena>();

        SerializedObject arenaData = new SerializedObject(arena);
        arenaData.FindProperty("playerSpawn").vector3Value = spawn;
        SerializedProperty wave = arenaData.FindProperty("wave");
        AddWaveEntry(wave, "Assets/Prefab/MeleeEnemy.prefab", 8);
        AddWaveEntry(wave, "Assets/Prefab/RangedEnemy.prefab", 5);
        // The plain ControllerEnemy.prefab is a placeholder capsule; this one has the model.
        AddWaveEntry(wave, "Assets/Prefab/ControllerEnemy (1).prefab", 2);
        arenaData.FindProperty("maxAlive").intValue = 40;
        arenaData.FindProperty("minSpawnDistance").floatValue = 6f;
        arenaData.FindProperty("maxSpawnDistance").floatValue = 18f;
        arenaData.ApplyModifiedPropertiesWithoutUndo();

        EditorSceneManager.MarkSceneDirty(scene);
    }

    private static Vector3 FindFloorCentre(GameObject[] roots)
    {
        foreach (GameObject root in roots)
        {
            foreach (BoxCollider box in root.GetComponentsInChildren<BoxCollider>(true))
            {
                if (box.gameObject.name != "Floor")
                    continue;

                // ControllerEnemy only starts its AoE when the ground under the player is on Environment.
                box.gameObject.layer = LayerMask.NameToLayer("Environment");

                Vector3 centre = box.transform.TransformPoint(box.center);
                float top = centre.y + box.transform.lossyScale.y * box.size.y * 0.5f;
                return new Vector3(centre.x, top, centre.z);
            }
        }

        return Vector3.zero;
    }

    private static void SetUpCamera(GameObject[] roots, Transform player, Vector3 spawn)
    {
        Camera camera = roots.SelectMany(root => root.GetComponentsInChildren<Camera>(true)).FirstOrDefault();
        if (camera == null)
        {
            GameObject cameraObject = new GameObject("Main Camera");
            SceneManager.MoveGameObjectToScene(cameraObject, player.gameObject.scene);
            camera = cameraObject.AddComponent<Camera>();
            cameraObject.AddComponent<AudioListener>();
        }

        camera.tag = "MainCamera";

        // Keep the demo fly-through around (disabled) so it can be switched back on for scenery shots.
        foreach (MonoBehaviour behaviour in camera.GetComponents<MonoBehaviour>())
        {
            if (behaviour.GetType().Name == "TowerDemoCamera")
                behaviour.enabled = false;
        }

        if (!camera.TryGetComponent(out FixedCameraFollow follow))
            follow = camera.gameObject.AddComponent<FixedCameraFollow>();
        SerializedObject followData = new SerializedObject(follow);
        followData.FindProperty("target").objectReferenceValue = player;
        followData.FindProperty("stayInPlace").boolValue = false;
        followData.ApplyModifiedPropertiesWithoutUndo();

        if (!camera.TryGetComponent(out FreeCamera freeCamera))
            freeCamera = camera.gameObject.AddComponent<FreeCamera>();
        SerializedObject freeData = new SerializedObject(freeCamera);
        freeData.FindProperty("player").objectReferenceValue = player;
        freeData.ApplyModifiedPropertiesWithoutUndo();

        Vector3 offset = followData.FindProperty("offset").vector3Value;
        camera.transform.SetPositionAndRotation(spawn + offset, Quaternion.Euler(followData.FindProperty("fixedRotation").vector3Value));
    }

    // References from the copied player to other Area2 objects can't be saved across scenes,
    // so null them out explicitly (scripts fall back to Camera.main / FindFirstObjectByType).
    private static void ClearExternalReferences(GameObject player)
    {
        HashSet<Object> own = new HashSet<Object>();
        foreach (Transform child in player.GetComponentsInChildren<Transform>(true))
        {
            own.Add(child.gameObject);
            foreach (Component component in child.GetComponents<Component>())
                own.Add(component);
        }

        foreach (Component component in player.GetComponentsInChildren<Component>(true))
        {
            if (component == null)
                continue;

            SerializedObject data = new SerializedObject(component);
            SerializedProperty property = data.GetIterator();
            bool changed = false;

            while (property.Next(true))
            {
                if (property.propertyType != SerializedPropertyType.ObjectReference)
                    continue;

                Object value = property.objectReferenceValue;
                if (value == null || own.Contains(value) || EditorUtility.IsPersistent(value))
                    continue;

                Debug.Log($"Cleared {component.GetType().Name}.{property.propertyPath} (pointed at {value.name} in Area2).");
                property.objectReferenceValue = null;
                changed = true;
            }

            if (changed)
                data.ApplyModifiedPropertiesWithoutUndo();
        }
    }

    // In Area2 the player hasn't picked the sword back up yet (Area3Encounter turns it on),
    // so the copied player's hand sword starts disabled.
    private static void EquipSword(GameObject player)
    {
        foreach (Transform child in player.GetComponentsInChildren<Transform>(true))
        {
            if (child.name == "SuperSword" && child.parent != null && child.parent.name == "DEF-hand.R")
                child.gameObject.SetActive(true);
        }
    }

    private static void AddWaveEntry(SerializedProperty wave, string prefabPath, int count)
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
        if (prefab == null)
        {
            Debug.LogWarning($"Missing enemy prefab {prefabPath}.");
            return;
        }

        int index = wave.arraySize;
        wave.InsertArrayElementAtIndex(index);
        SerializedProperty entry = wave.GetArrayElementAtIndex(index);
        entry.FindPropertyRelative("prefab").objectReferenceValue = prefab;
        entry.FindPropertyRelative("count").intValue = count;
    }
}

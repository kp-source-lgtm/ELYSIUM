using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class ExitCallout : MonoBehaviour
{
    private const string Label = "PROCEED";
    private const string FontPath = "Fonts/Audiowide-Regular";
    private const float CheckInterval = 0.5f;
    private const float ClearHold = 0.5f;
    private const float MarkerHeight = 1f;

    private static readonly string[] ExcludedScenes = { "BossArena", "Battlefield3" };

    private readonly List<Health> enemies = new List<Health>();
    private AreaExit[] exits;
    private PlayerController player;
    private LevelDirector director;
    private Transform marker;
    private PickupCallout callout;
    private AreaExit shownExit;
    private float nextCheck;
    private float clearSince = -1f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Register()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        foreach (string excluded in ExcludedScenes)
        {
            if (scene.name == excluded)
                return;
        }

        var installer = new GameObject("ExitCallout");
        SceneManager.MoveGameObjectToScene(installer, scene);
        installer.AddComponent<ExitCallout>();
    }

    private void Start()
    {
        exits = FindObjectsByType<AreaExit>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        player = FindAnyObjectByType<PlayerController>();
        director = FindAnyObjectByType<LevelDirector>(FindObjectsInactive.Include);

        foreach (Health health in FindObjectsByType<Health>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (health.GetComponent<EnemyBase>() != null)
                enemies.Add(health);
        }

        if (exits.Length == 0 || player == null || (director == null && enemies.Count == 0 && !HasSpawningEncounter()))
        {
            Destroy(gameObject);
            return;
        }

        marker = new GameObject("ExitCalloutTarget").transform;
        marker.SetParent(transform, false);
    }

    private static bool HasSpawningEncounter()
    {
        return FindAnyObjectByType<Area3Encounter>(FindObjectsInactive.Include) != null;
    }

    private void Update()
    {
        if (player == null)
            return;

        if (callout != null)
        {
            if (shownExit == null || !IsOpen(shownExit))
            {
                callout.Hide();
                callout = null;
                shownExit = null;
            }
            else
            {
                PlaceMarker(shownExit);
            }

            return;
        }

        AreaExit open;

        if (director != null)
        {
            if (!director.IsFinished)
                return;

            open = OpenExit();

            if (open == null)
                return;
        }
        else
        {
            if (Time.unscaledTime < nextCheck)
                return;

            nextCheck = Time.unscaledTime + CheckInterval;
            open = OpenExit();

            if (open == null || EnemiesRemain())
            {
                clearSince = -1f;
                return;
            }

            if (clearSince < 0f)
                clearSince = Time.unscaledTime;

            if (Time.unscaledTime - clearSince < ClearHold)
                return;
        }

        shownExit = open;
        PlaceMarker(open);
        callout = PickupCallout.Create(marker, Label, null, Resources.Load<Font>(FontPath));
        callout.KeepOnScreen = true;
    }

    private AreaExit OpenExit()
    {
        AreaExit nearest = null;
        float nearestDistance = float.MaxValue;

        foreach (AreaExit exit in exits)
        {
            if (exit == null || !IsOpen(exit))
                continue;

            float distance = (ExitBounds(exit).ClosestPoint(player.transform.position) - player.transform.position).sqrMagnitude;

            if (distance < nearestDistance)
            {
                nearestDistance = distance;
                nearest = exit;
            }
        }

        return nearest;
    }

    private bool EnemiesRemain()
    {
        foreach (Health enemy in enemies)
        {
            if (enemy != null && !enemy.IsDead)
                return true;
        }

        foreach (EnemyBase enemy in FindObjectsByType<EnemyBase>(FindObjectsSortMode.None))
        {
            Health health = enemy.GetComponent<Health>();
            if (health != null && !health.IsDead)
                return true;
        }

        return false;
    }

    private static bool IsOpen(AreaExit exit)
    {
        if (!exit.isActiveAndEnabled)
            return false;

        Collider trigger = exit.GetComponent<Collider>();
        return trigger != null && trigger.enabled;
    }

    private static Bounds ExitBounds(AreaExit exit)
    {
        Collider trigger = exit.GetComponent<Collider>();
        return trigger != null ? trigger.bounds : new Bounds(exit.transform.position, Vector3.zero);
    }

    private void PlaceMarker(AreaExit exit)
    {
        Bounds bounds = ExitBounds(exit);
        Vector3 playerPosition = player.transform.position;
        Vector3 point = bounds.ClosestPoint(playerPosition);
        point.y = Mathf.Clamp(playerPosition.y + MarkerHeight, bounds.min.y, bounds.max.y);
        marker.position = point;
    }

    private void OnDestroy()
    {
        if (callout != null)
            Destroy(callout.gameObject);
    }
}

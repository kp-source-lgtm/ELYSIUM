using System;
using System.Collections.Generic;
using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;

// Turns a scenery scene into a sandbox fight: bakes a NavMesh from the scene's colliders at runtime,
// drops the player on it and keeps spawning waves of enemies around them.
// Added to Scenetest2 / TestSceneTower by Tools > Film Mode > Make Test Scenes Fightable.
public class CombatArena : MonoBehaviour
{
    [Serializable]
    public class WaveEntry
    {
        public GameObject prefab;
        public int count = 1;
    }

    [Header("Enemies")]
    [SerializeField] private WaveEntry[] wave = Array.Empty<WaveEntry>();
    [SerializeField] private int maxAlive = 24;
    [SerializeField] private float minSpawnDistance = 7f;
    [SerializeField] private float maxSpawnDistance = 15f;
    [SerializeField] private float enemyHeight = 1f;

    [Header("Waves")]
    [SerializeField] private float firstWaveDelay = 1.5f;
    [SerializeField] private bool autoRespawn = true;
    [SerializeField] private float respawnDelay = 3f;
    [SerializeField] private Key spawnWaveKey = Key.F3;
    [SerializeField] private Key clearKey = Key.F4;

    [Header("Player")]
    [SerializeField] private Vector3 playerSpawn;

    private readonly List<Health> enemies = new List<Health>();
    private Transform player;
    private float nextWaveTime;
    private bool waitingForWave;

    private void Start()
    {
        BuildNavMesh();

        PlayerController controller = FindFirstObjectByType<PlayerController>();
        if (controller != null)
        {
            player = controller.transform;
            controller.InCombat = true;
            PlacePlayer(controller);
        }

        nextWaveTime = Time.time + firstWaveDelay;
        waitingForWave = true;
    }

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard != null)
        {
            if (keyboard[spawnWaveKey].wasPressedThisFrame)
                SpawnWave();

            if (keyboard[clearKey].wasPressedThisFrame)
                ClearEnemies();
        }

        enemies.RemoveAll(enemy => enemy == null);

        if (!waitingForWave && autoRespawn && EnemySpawn.CountAlive(enemies) == 0)
        {
            waitingForWave = true;
            nextWaveTime = Time.time + respawnDelay;
        }

        if (waitingForWave && Time.time >= nextWaveTime)
            SpawnWave();
    }

    private void BuildNavMesh()
    {
        NavMeshSurface surface = gameObject.AddComponent<NavMeshSurface>();
        surface.collectObjects = CollectObjects.All;
        surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
        surface.layerMask = ~LayerMask.GetMask("Player", "Enemy", "UI", "Ignore Raycast");
        surface.BuildNavMesh();
    }

    private void PlacePlayer(PlayerController controller)
    {
        if (!NavMesh.SamplePosition(playerSpawn, out NavMeshHit hit, 20f, NavMesh.AllAreas))
            return;

        CharacterController characterController = controller.GetComponent<CharacterController>();
        if (characterController != null)
            characterController.enabled = false;

        controller.transform.position = hit.position + Vector3.up * 0.1f;

        if (characterController != null)
            characterController.enabled = true;
    }

    public void SpawnWave()
    {
        waitingForWave = false;
        if (player == null)
            return;

        foreach (WaveEntry entry in wave)
        {
            for (int i = 0; i < entry.count; i++)
            {
                if (EnemySpawn.CountAlive(enemies) >= maxAlive)
                    return;

                if (!TryFindSpawnPoint(out Vector3 point))
                    continue;

                Health enemy = new EnemySpawn(entry.prefab, point + Vector3.up * enemyHeight).Spawn(player.position);
                if (enemy != null)
                    enemies.Add(enemy);
            }
        }
    }

    private bool TryFindSpawnPoint(out Vector3 point)
    {
        NavMeshPath path = new NavMeshPath();

        for (int attempt = 0; attempt < 30; attempt++)
        {
            Vector2 direction = UnityEngine.Random.insideUnitCircle.normalized;
            float distance = UnityEngine.Random.Range(minSpawnDistance, maxSpawnDistance);
            Vector3 candidate = player.position + new Vector3(direction.x, 0f, direction.y) * distance;

            if (!NavMesh.SamplePosition(candidate, out NavMeshHit hit, 2f, NavMesh.AllAreas))
                continue;

            // Rejects spots on top of machinery or behind walls the enemy could never walk out of.
            if (!NavMesh.CalculatePath(hit.position, player.position, NavMesh.AllAreas, path)
                || path.status != NavMeshPathStatus.PathComplete)
                continue;

            point = hit.position;
            return true;
        }

        point = Vector3.zero;
        return false;
    }

    private void ClearEnemies()
    {
        foreach (Health enemy in enemies)
        {
            if (enemy != null)
                Destroy(enemy.gameObject);
        }

        enemies.Clear();
        waitingForWave = autoRespawn;
        nextWaveTime = Time.time + respawnDelay;
    }
}

using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class EnemySpawn
{
    public GameObject prefab;
    public Vector3 position;
    [Tooltip("Dormant enemies stand still and never attack, like training dummies.")]
    public bool dormant;

    public EnemySpawn() { }

    public EnemySpawn(GameObject prefab, Vector3 position, bool dormant = false)
    {
        this.prefab = prefab;
        this.position = position;
        this.dormant = dormant;
    }

    // Spawns the enemy facing lookAt. Returns its Health, or null if nothing was spawned.
    public Health Spawn(Vector3 lookAt)
    {
        if (prefab == null)
            return null;

        Vector3 facing = lookAt - position;
        facing.y = 0f;
        Quaternion rotation = facing.sqrMagnitude > 0.01f ? Quaternion.LookRotation(facing) : Quaternion.identity;

        GameObject enemy = UnityEngine.Object.Instantiate(prefab, position, rotation);

        // Disabling the AI before its Start runs leaves the enemy standing where it spawned.
        foreach (EnemyBase brain in enemy.GetComponentsInChildren<EnemyBase>())
        {
            if (dormant)
                brain.enabled = false;
            else
                brain.IgnoreAreaProgress();
        }

        return enemy.GetComponent<Health>();
    }

    public static int CountAlive(List<Health> enemies)
    {
        int alive = 0;

        foreach (Health enemy in enemies)
        {
            if (enemy != null && !enemy.IsDead)
                alive++;
        }

        return alive;
    }
}

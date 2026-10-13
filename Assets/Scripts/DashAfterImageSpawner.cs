using System.Collections;
using UnityEngine;

[RequireComponent(typeof(PlayerController))]
public class DashAfterimageSpawner : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private PlayerController playerController;
    [SerializeField] private SkinnedMeshRenderer skinnedMeshRenderer;
    [SerializeField] private Material afterimageMaterial;

    [Header("Afterimage Settings")]
    [SerializeField] private int afterimageCount = 3;
    [SerializeField] private float spawnInterval = 0.06f;
    [SerializeField] private float lifetime = 0.3f;

    [Header("Lightning Effect")]
    [SerializeField] private GameObject sparkEffect;
    [SerializeField] private float sparkScale = 0.8f;
    [SerializeField] private Vector3 sparkOffset = Vector3.zero;
    [SerializeField] private float sparkLifetime = 0.6f;
    [SerializeField] private float sparkFadeTime = 1f;

    private const float MinimumSparkLifetime = 0.6f;

    private bool wasDashing;
    private int spawnedDuringCurrentDash;
    private float nextSpawnTime;

    private void Awake()
    {
        if (playerController == null)
            playerController = GetComponent<PlayerController>();
    }

    private void Update()
    {
        bool isDashing = playerController.IsDashing;

        if (isDashing && !wasDashing)
            BeginAfterimageSequence();

        if (isDashing)
            TrySpawnAfterimage();

        wasDashing = isDashing;
    }

    private void BeginAfterimageSequence()
    {
        spawnedDuringCurrentDash = 0;
        nextSpawnTime = Time.time;
    }

    private void TrySpawnAfterimage()
    {
        if (spawnedDuringCurrentDash >= afterimageCount)
            return;

        if (Time.time < nextSpawnTime)
            return;

        SpawnAfterimage();
        SpawnSpark();

        spawnedDuringCurrentDash++;
        nextSpawnTime += spawnInterval;
    }

    private void SpawnAfterimage()
    {
        if (skinnedMeshRenderer == null)
            return;

        Mesh bakedMesh = new Mesh();
        skinnedMeshRenderer.BakeMesh(bakedMesh);

        GameObject ghost = new GameObject("DashAfterimage");

        ghost.transform.position = skinnedMeshRenderer.transform.position;
        ghost.transform.rotation = skinnedMeshRenderer.transform.rotation;
        ghost.transform.localScale = skinnedMeshRenderer.transform.lossyScale;

        MeshFilter meshFilter = ghost.AddComponent<MeshFilter>();
        meshFilter.sharedMesh = bakedMesh;

        MeshRenderer meshRenderer = ghost.AddComponent<MeshRenderer>();

        if (afterimageMaterial != null)
        {
            Material ghostMaterial = new Material(afterimageMaterial);
            meshRenderer.material = ghostMaterial;
        }
        else
        {
            meshRenderer.material = new Material(skinnedMeshRenderer.material);
        }

        AfterimageGhost ghostScript = ghost.AddComponent<AfterimageGhost>();
        ghostScript.SetLifetime(lifetime);
    }

    private void SpawnSpark()
    {
        if (sparkEffect == null)
            return;

        Vector3 position = transform.position + transform.rotation * sparkOffset;
        Quaternion rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);

        GameObject spark = Instantiate(sparkEffect, position, rotation);
        spark.transform.localScale = Vector3.one * sparkScale;

        ParticleSystem[] systems = spark.GetComponentsInChildren<ParticleSystem>(true);

        foreach (ParticleSystem system in systems)
        {
            ParticleSystem.MainModule main = system.main;
            main.loop = true;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;
        }

        float emitTime = Mathf.Max(sparkLifetime, MinimumSparkLifetime);
        StartCoroutine(StopSparkAfter(systems, emitTime));
        Destroy(spark, emitTime + Mathf.Max(sparkFadeTime, 0f));
    }

    private IEnumerator StopSparkAfter(ParticleSystem[] systems, float delay)
    {
        yield return new WaitForSeconds(delay);

        foreach (ParticleSystem system in systems)
        {
            if (system != null)
                system.Stop(false, ParticleSystemStopBehavior.StopEmitting);
        }
    }
}
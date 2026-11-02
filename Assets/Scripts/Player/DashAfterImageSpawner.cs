using System.Collections;
using System.Collections.Generic;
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
    [SerializeField] private int sparkEveryAfterimages = 1;

    [Header("Lightning Blur")]
    [SerializeField] private bool hideBodyWhileDashing = true;
    [SerializeField] private GameObject slashEffect;
    [SerializeField] private float slashInterval = 0.03f;
    [SerializeField] private float slashScale = 0.55f;
    [SerializeField] private Vector3 slashOffset = Vector3.zero;
    [SerializeField] private float slashMaxTilt = 70f;
    [SerializeField] private float slashLifetime = 0.5f;

    private const float MinimumSparkLifetime = 0.6f;

    private readonly List<Renderer> bodyRenderers = new List<Renderer>();
    private readonly List<Renderer> hiddenRenderers = new List<Renderer>();
    private Animator[] bodyAnimators;
    private AnimatorCullingMode[] savedCullingModes;
    private float nextSlashTime;

    private bool wasDashing;
    private int spawnedDuringCurrentDash;
    private float nextSpawnTime;

    private void Awake()
    {
        if (playerController == null)
            playerController = GetComponent<PlayerController>();

        foreach (Renderer bodyRenderer in GetComponentsInChildren<Renderer>(true))
        {
            if (bodyRenderer is MeshRenderer || bodyRenderer is SkinnedMeshRenderer)
                bodyRenderers.Add(bodyRenderer);
        }

        bodyAnimators = GetComponentsInChildren<Animator>(true);
        savedCullingModes = new AnimatorCullingMode[bodyAnimators.Length];
    }

    private void OnDisable()
    {
        ShowBody();
        wasDashing = false;
    }

    private void Update()
    {
        bool isDashing = playerController.IsDashing;

        if (isDashing && !wasDashing)
            BeginAfterimageSequence();
        else if (!isDashing && wasDashing)
            ShowBody();

        if (isDashing)
        {
            TrySpawnAfterimage();
            TrySpawnSlash();
        }

        wasDashing = isDashing;
    }

    private void BeginAfterimageSequence()
    {
        spawnedDuringCurrentDash = 0;
        nextSpawnTime = Time.time;
        nextSlashTime = Time.time;

        if (hideBodyWhileDashing)
            HideBody();
    }

    private void HideBody()
    {
        hiddenRenderers.Clear();

        for (int i = 0; i < bodyAnimators.Length; i++)
        {
            if (bodyAnimators[i] == null)
                continue;

            savedCullingModes[i] = bodyAnimators[i].cullingMode;
            bodyAnimators[i].cullingMode = AnimatorCullingMode.AlwaysAnimate;
        }

        foreach (Renderer bodyRenderer in bodyRenderers)
        {
            if (bodyRenderer == null || !bodyRenderer.enabled)
                continue;

            bodyRenderer.enabled = false;
            hiddenRenderers.Add(bodyRenderer);
        }
    }

    private void ShowBody()
    {
        if (hiddenRenderers.Count == 0)
            return;

        for (int i = 0; i < bodyAnimators.Length; i++)
        {
            if (bodyAnimators[i] != null)
                bodyAnimators[i].cullingMode = savedCullingModes[i];
        }

        foreach (Renderer bodyRenderer in hiddenRenderers)
        {
            if (bodyRenderer != null)
                bodyRenderer.enabled = true;
        }

        hiddenRenderers.Clear();
    }

    private void TrySpawnSlash()
    {
        if (slashEffect == null || Time.time < nextSlashTime)
            return;

        nextSlashTime = Time.time + Mathf.Max(slashInterval, 0.01f);

        Vector3 position = transform.position + transform.rotation * slashOffset;
        Quaternion rotation = Quaternion.Euler(Random.Range(-slashMaxTilt, slashMaxTilt), Random.Range(0f, 360f), Random.Range(-slashMaxTilt, slashMaxTilt));

        GameObject slash = Instantiate(slashEffect, position, rotation);
        slash.transform.localScale = Vector3.one * slashScale;

        foreach (ParticleSystem system in slash.GetComponentsInChildren<ParticleSystem>(true))
        {
            ParticleSystem.MainModule main = system.main;
            main.loop = false;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;
        }

        Destroy(slash, slashLifetime);
    }

    private void TrySpawnAfterimage()
    {
        if (spawnedDuringCurrentDash >= afterimageCount)
            return;

        if (Time.time < nextSpawnTime)
            return;

        SpawnAfterimage();

        if (spawnedDuringCurrentDash % Mathf.Max(sparkEveryAfterimages, 1) == 0)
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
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
}
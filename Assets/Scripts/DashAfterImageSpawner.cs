using UnityEngine;

[RequireComponent(typeof(PlayerController))]
public class DashAfterimageSpawner : MonoBehaviour
{
    [Header("References")]
    [SerializeField]
    private PlayerController playerController;

    [SerializeField]
    private GameObject afterimagePrefab;

    [SerializeField]
    private Transform visualSource;

    [Header("Afterimage Settings")]
    [SerializeField]
    private int afterimageCount = 3;

    [SerializeField]
    private float spawnInterval = 0.06f;

    private bool wasDashing;
    private int spawnedDuringCurrentDash;
    private float nextSpawnTime;

    private void Awake()
    {
        if (playerController == null)
        {
            playerController = GetComponent<PlayerController>();
        }

        if (visualSource == null)
            visualSource = transform;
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
        if (afterimagePrefab == null)
        {
            Debug.LogWarning(
                "No afterimage prefab has been assigned.",
                this
            );

            return;
        }

        Instantiate(afterimagePrefab, visualSource.position, visualSource.rotation
        );
    }
}
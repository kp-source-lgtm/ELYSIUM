using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public class Area3Encounter : MonoBehaviour
{
    [Header("Sword Pickup")]
    [SerializeField] private GameObject pedestalSword;
    [SerializeField] private GameObject playerSword;
    [SerializeField] private GameObject[] objectiveMarkers;
    [SerializeField] private float pickupRadius = 2.5f;

    [Header("Waves")]
    [SerializeField] private GameObject[] waves;
    [SerializeField] private float delayBetweenWaves = 1.5f;

    [Header("Opening")]
    [SerializeField] private Transform[] treesToBurn;
    [SerializeField] private GameObject[] wallsToRemove;
    [SerializeField] private float burnDuration = 2.5f;
    [SerializeField] private float burnStagger = 0.25f;
    [SerializeField] private Color emberColor = new Color(1f, 0.35f, 0.08f);
    [SerializeField] private Color charredColor = new Color(0.06f, 0.05f, 0.05f);

    [Header("Navigation")]
    [SerializeField] private Vector3 navMeshCenter = new Vector3(-1.5f, 0f, 10f);
    [SerializeField] private Vector2 navMeshSize = new Vector2(64f, 59f);

    private PlayerController player;
    private bool swordTaken;
    private NavMeshDataInstance navMeshInstance;

    private void Awake()
    {
        BuildNavMesh();

        foreach (GameObject wave in waves)
        {
            if (wave != null)
                wave.SetActive(false);
        }
    }

    private void Start()
    {
        player = FindAnyObjectByType<PlayerController>();
    }

    private void OnDestroy()
    {
        navMeshInstance.Remove();
    }

    private void Update()
    {
        if (swordTaken || player == null || pedestalSword == null)
            return;

        Vector3 offset = player.transform.position - pedestalSword.transform.position;
        offset.y = 0f;

        if (offset.sqrMagnitude <= pickupRadius * pickupRadius)
            TakeSword();
    }

    private void TakeSword()
    {
        swordTaken = true;
        pedestalSword.SetActive(false);

        if (playerSword != null)
            playerSword.SetActive(true);

        foreach (GameObject marker in objectiveMarkers)
        {
            if (marker != null)
                marker.SetActive(false);
        }

        player.InCombat = true;
        StartCoroutine(RunEncounter());
    }

    private IEnumerator RunEncounter()
    {
        for (int i = 0; i < waves.Length; i++)
        {
            if (i > 0)
                yield return new WaitForSeconds(delayBetweenWaves);

            yield return RunWave(waves[i]);
        }

        yield return BurnOpening();
    }

    private IEnumerator RunWave(GameObject wave)
    {
        if (wave == null)
            yield break;

        List<Health> enemies = new List<Health>(wave.GetComponentsInChildren<Health>(true));
        wave.SetActive(true);

        while (enemies.Exists(enemy => enemy != null && !enemy.IsDead))
            yield return null;
    }

    private IEnumerator BurnOpening()
    {
        for (int i = 0; i < treesToBurn.Length; i++)
        {
            if (treesToBurn[i] != null)
                StartCoroutine(BurnTree(treesToBurn[i], i * burnStagger));
        }

        yield return new WaitForSeconds(burnDuration + treesToBurn.Length * burnStagger);

        foreach (GameObject wall in wallsToRemove)
        {
            if (wall != null)
                Destroy(wall);
        }
    }

    private IEnumerator BurnTree(Transform tree, float delay)
    {
        yield return new WaitForSeconds(delay);

        List<Material> materials = new List<Material>();
        List<Color> startColors = new List<Color>();

        foreach (Renderer treeRenderer in tree.GetComponentsInChildren<Renderer>())
        {
            foreach (Material material in treeRenderer.materials)
            {
                materials.Add(material);
                startColors.Add(GetColor(material));
            }
        }

        Vector3 startScale = tree.localScale;
        Vector3 burntScale = new Vector3(startScale.x * 0.6f, startScale.y * 0.05f, startScale.z * 0.6f);
        float elapsed = 0f;

        while (elapsed < burnDuration)
        {
            elapsed += Time.deltaTime;
            float progress = Mathf.Clamp01(elapsed / burnDuration);

            for (int i = 0; i < materials.Count; i++)
                SetColor(materials[i], BurnColor(startColors[i], progress));

            float collapse = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.4f, 1f, progress));
            tree.localScale = Vector3.Lerp(startScale, burntScale, collapse);

            yield return null;
        }

        foreach (Material material in materials)
            Destroy(material);

        Destroy(tree.gameObject);
    }

    private Color BurnColor(Color startColor, float progress)
    {
        if (progress < 0.45f)
            return Color.Lerp(startColor, emberColor, progress / 0.45f);

        return Color.Lerp(emberColor, charredColor, (progress - 0.45f) / 0.55f);
    }

    private static Color GetColor(Material material)
    {
        if (material.HasProperty("_BaseColor"))
            return material.GetColor("_BaseColor");

        if (material.HasProperty("_Color"))
            return material.GetColor("_Color");

        return Color.white;
    }

    private static void SetColor(Material material, Color color)
    {
        if (material.HasProperty("_BaseColor"))
            material.SetColor("_BaseColor", color);

        if (material.HasProperty("_Color"))
            material.SetColor("_Color", color);
    }

    private void BuildNavMesh()
    {
        NavMeshBuildSource floor = new NavMeshBuildSource
        {
            shape = NavMeshBuildSourceShape.Box,
            size = new Vector3(navMeshSize.x, 0.1f, navMeshSize.y),
            transform = Matrix4x4.Translate(navMeshCenter + Vector3.down * 0.05f),
            area = 0
        };

        Bounds bounds = new Bounds(navMeshCenter, new Vector3(navMeshSize.x, 4f, navMeshSize.y));

        NavMeshData data = NavMeshBuilder.BuildNavMeshData(
            NavMesh.GetSettingsByID(0),
            new List<NavMeshBuildSource> { floor },
            bounds,
            Vector3.zero,
            Quaternion.identity
        );

        navMeshInstance = NavMesh.AddNavMeshData(data);
    }
}

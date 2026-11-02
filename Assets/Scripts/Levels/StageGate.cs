using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// The boundary between two stages: a tree line that burns open when the stage behind it is
// cleared, and a barricade that rises to seal the player in when the next stage begins.
public class StageGate : MonoBehaviour
{
    [Header("Burnable Barrier")]
    [SerializeField] private Transform[] treesToBurn;
    [SerializeField] private GameObject[] wallsToRemove;
    [SerializeField] private float burnDuration = 2.5f;
    [SerializeField] private float burnStagger = 0.08f;
    [SerializeField] private Color emberColor = new Color(1f, 0.35f, 0.08f);
    [SerializeField] private Color charredColor = new Color(0.06f, 0.05f, 0.05f);

    [Header("Seal")]
    [SerializeField] private GameObject seal;
    [SerializeField] private float sealDepth = 3f;
    [SerializeField] private float sealRiseTime = 0.6f;

    [Header("Doors")]
    [SerializeField] private Transform[] doors = new Transform[0];
    [SerializeField] private Vector3[] doorOffsets = new Vector3[0];
    [SerializeField] private float doorOpenTime = 4f;
    [SerializeField] private float doorShake = 0.04f;

    [Header("Door Rumble")]
    [SerializeField] private AudioClip doorRumble;
    [SerializeField] [Range(0f, 1f)] private float rumbleVolume = 0.8f;
    [SerializeField] private float rumbleFadeOutTime = 0.75f;
    [SerializeField] [Range(0f, 1f)] private float rumbleSpatialBlend = 0f;

    public bool IsOpen { get; private set; }

    private void Awake()
    {
        if (seal != null)
            seal.SetActive(false);
    }

    public IEnumerator Open()
    {
        if (IsOpen)
            yield break;

        IsOpen = true;
        StartCoroutine(BurnTrees(this, treesToBurn, burnDuration, burnStagger, emberColor, charredColor));

        if (doors.Length > 0)
            yield return SlideDoors();

        RemoveWalls();
    }

    private IEnumerator SlideDoors()
    {
        if (doors.Length == 0)
            yield break;

        Vector3[] closed = new Vector3[doors.Length];
        for (int i = 0; i < doors.Length; i++)
            closed[i] = doors[i] != null ? doors[i].localPosition : Vector3.zero;

        AudioSource rumble = StartRumble();
        float fadeTime = Mathf.Min(rumbleFadeOutTime, doorOpenTime);

        for (float t = 0f; t < doorOpenTime; t += Time.deltaTime)
        {
            float progress = Mathf.SmoothStep(0f, 1f, t / doorOpenTime);
            Vector3 shake = Random.insideUnitSphere * doorShake * (1f - progress);

            if (rumble != null && fadeTime > 0f)
                rumble.volume = rumbleVolume * Mathf.Clamp01((doorOpenTime - t) / fadeTime);

            for (int i = 0; i < doors.Length; i++)
            {
                if (doors[i] != null)
                    doors[i].localPosition = closed[i] + DoorOffset(i) * progress + shake;
            }

            yield return null;
        }

        for (int i = 0; i < doors.Length; i++)
        {
            if (doors[i] != null)
                doors[i].localPosition = closed[i] + DoorOffset(i);
        }

        if (rumble != null)
            Destroy(rumble);
    }

    private AudioSource StartRumble()
    {
        if (doorRumble == null)
            return null;

        AudioSource source = gameObject.AddComponent<AudioSource>();
        source.clip = doorRumble;
        source.playOnAwake = false;
        source.loop = doorRumble.length < doorOpenTime;
        source.spatialBlend = rumbleSpatialBlend;
        source.dopplerLevel = 0f;
        source.volume = rumbleVolume;
        source.Play();
        return source;
    }

    private Vector3 DoorOffset(int index)
    {
        return index < doorOffsets.Length ? doorOffsets[index] : Vector3.zero;
    }

    public void OpenImmediately()
    {
        IsOpen = true;

        foreach (Transform tree in treesToBurn)
        {
            if (tree != null)
                Destroy(tree.gameObject);
        }

        for (int i = 0; i < doors.Length; i++)
        {
            if (doors[i] != null)
                doors[i].localPosition += DoorOffset(i);
        }

        RemoveWalls();
    }

    public void Seal()
    {
        if (seal != null && !seal.activeSelf)
            StartCoroutine(RaiseSeal());
    }

    private void RemoveWalls()
    {
        foreach (GameObject wall in wallsToRemove)
        {
            if (wall != null)
                Destroy(wall);
        }
    }

    private IEnumerator RaiseSeal()
    {
        Vector3 raised = seal.transform.localPosition;
        Vector3 lowered = raised + Vector3.down * sealDepth;

        seal.transform.localPosition = lowered;
        seal.SetActive(true);

        for (float t = 0f; t < sealRiseTime; t += Time.deltaTime)
        {
            seal.transform.localPosition = Vector3.Lerp(lowered, raised, Mathf.SmoothStep(0f, 1f, t / sealRiseTime));
            yield return null;
        }

        seal.transform.localPosition = raised;
    }

    public static IEnumerator BurnTrees(MonoBehaviour runner, Transform[] trees, float duration, float stagger, Color ember, Color charred)
    {
        for (int i = 0; i < trees.Length; i++)
        {
            if (trees[i] == null)
                continue;

            foreach (Collider blocker in trees[i].GetComponentsInChildren<Collider>())
                blocker.enabled = false;

            runner.StartCoroutine(BurnTree(trees[i], i * stagger, duration, ember, charred));
        }

        yield return new WaitForSeconds(duration + trees.Length * stagger);
    }

    private static IEnumerator BurnTree(Transform tree, float delay, float duration, Color ember, Color charred)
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

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float progress = Mathf.Clamp01(elapsed / duration);

            for (int i = 0; i < materials.Count; i++)
                SetColor(materials[i], BurnColor(startColors[i], progress, ember, charred));

            float collapse = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.4f, 1f, progress));
            tree.localScale = Vector3.Lerp(startScale, burntScale, collapse);

            yield return null;
        }

        foreach (Material material in materials)
            Destroy(material);

        Destroy(tree.gameObject);
    }

    private static Color BurnColor(Color startColor, float progress, Color ember, Color charred)
    {
        if (progress < 0.45f)
            return Color.Lerp(startColor, ember, progress / 0.45f);

        return Color.Lerp(ember, charred, (progress - 0.45f) / 0.55f);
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

#if UNITY_EDITOR
    public void EditorSetup(Transform[] trees, GameObject[] walls, GameObject sealObject)
    {
        treesToBurn = trees;
        wallsToRemove = walls;
        seal = sealObject;
    }

    public void EditorSetupDoors(Transform[] doorTransforms, Vector3[] offsets, float openTime)
    {
        doors = doorTransforms;
        doorOffsets = offsets;
        doorOpenTime = openTime;
    }
#endif
}

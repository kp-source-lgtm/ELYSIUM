using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class OccluderCutout : MonoBehaviour
{
    private const string TemplatePath = "OccluderCutout";
    private const string ReplacedShaderName = "Standard";
    private static readonly int OcclusionFadeId = Shader.PropertyToID("_OcclusionFade");

    [SerializeField] private string[] occluderRootNames = { "Catwalks", "South Void Backdrop" };
    [SerializeField] private float fadedAmount = 0.75f;
    [SerializeField] private float fadeSpeed = 5f;
    [SerializeField] private float[] targetHeights = { 0.3f, 1f, 1.8f };
    [SerializeField] private float targetClearance = 0.75f;
    [SerializeField] private float minimumHeightAbovePlayer = 1.2f;

    private class OccluderGroup
    {
        public readonly List<Renderer> renderers = new List<Renderer>();
        public readonly List<Collider> colliders = new List<Collider>();
        public float fade;
        public bool occluding;
    }

    private readonly Dictionary<Material, Material> replacements = new Dictionary<Material, Material>();
    private readonly List<OccluderGroup> groups = new List<OccluderGroup>();
    private MaterialPropertyBlock propertyBlock;
    private Transform target;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Install()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        Attach();
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        Attach();
    }

    private static void Attach()
    {
        FixedCameraFollow follow = FindAnyObjectByType<FixedCameraFollow>();
        Camera camera = follow != null ? follow.GetComponent<Camera>() : Camera.main;

        if (camera == null || camera.GetComponent<OccluderCutout>() != null)
            return;

        if (FindAnyObjectByType<PlayerController>() == null)
            return;

        camera.gameObject.AddComponent<OccluderCutout>();
    }

    private void Start()
    {
        propertyBlock = new MaterialPropertyBlock();

        PlayerController player = FindAnyObjectByType<PlayerController>();
        if (player != null)
            target = player.transform;

        Material template = Resources.Load<Material>(TemplatePath);

        if (template == null)
        {
            enabled = false;
            return;
        }

        CollectGroups(template.shader);

        if (groups.Count == 0)
            enabled = false;
    }

    private void CollectGroups(Shader fadeShader)
    {
        groups.Clear();

        foreach (Transform candidate in FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (System.Array.IndexOf(occluderRootNames, candidate.name) < 0)
                continue;

            OccluderGroup group = new OccluderGroup();

            foreach (MeshRenderer occluder in candidate.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (!ReplaceMaterials(occluder, fadeShader))
                    continue;

                group.renderers.Add(occluder);

                Collider shape = occluder.GetComponent<Collider>();
                if (shape != null)
                    group.colliders.Add(shape);
            }

            if (group.renderers.Count > 0)
                groups.Add(group);
        }
    }

    private bool ReplaceMaterials(MeshRenderer occluder, Shader fadeShader)
    {
        Material[] materials = occluder.sharedMaterials;
        bool changed = false;

        for (int i = 0; i < materials.Length; i++)
        {
            Material original = materials[i];

            if (original == null || original.shader == null || original.shader.name != ReplacedShaderName)
                continue;

            if (!replacements.TryGetValue(original, out Material replacement))
            {
                replacement = new Material(original) { shader = fadeShader, name = original.name + " (Fade)" };
                replacements.Add(original, replacement);
            }

            materials[i] = replacement;
            changed = true;
        }

        if (changed)
            occluder.sharedMaterials = materials;

        return changed;
    }

    private void LateUpdate()
    {
        if (target == null || !target.gameObject.activeInHierarchy)
        {
            ClearAll();
            return;
        }

        Vector3 origin = transform.position;

        foreach (OccluderGroup group in groups)
        {
            group.occluding = Blocks(group, origin);
            UpdateFade(group);
        }
    }

    private bool Blocks(OccluderGroup group, Vector3 origin)
    {
        float minimumHeight = target.position.y + minimumHeightAbovePlayer;

        foreach (float height in targetHeights)
        {
            Vector3 point = target.position + Vector3.up * height;
            Vector3 toPoint = point - origin;
            float distance = toPoint.magnitude;

            if (distance < 0.01f)
                continue;

            Ray ray = new Ray(origin, toPoint / distance);
            float reach = distance - targetClearance;

            if (group.colliders.Count > 0)
            {
                foreach (Collider shape in group.colliders)
                {
                    if (shape != null && shape.enabled && shape.gameObject.activeInHierarchy && shape.Raycast(ray, out RaycastHit hit, reach) && hit.point.y > minimumHeight)
                        return true;
                }

                continue;
            }

            foreach (Renderer occluder in group.renderers)
            {
                if (occluder == null || !occluder.enabled || !occluder.gameObject.activeInHierarchy)
                    continue;

                if (occluder.bounds.IntersectRay(ray, out float hitDistance) && hitDistance < reach && ray.GetPoint(hitDistance).y > minimumHeight)
                    return true;
            }
        }

        return false;
    }

    private void UpdateFade(OccluderGroup group)
    {
        float goal = group.occluding ? fadedAmount : 0f;

        if (Mathf.Approximately(group.fade, goal))
            return;

        group.fade = Mathf.MoveTowards(group.fade, goal, fadeSpeed * Time.unscaledDeltaTime);
        Apply(group);
    }

    private void Apply(OccluderGroup group)
    {
        foreach (Renderer occluder in group.renderers)
        {
            if (occluder == null)
                continue;

            occluder.GetPropertyBlock(propertyBlock);
            propertyBlock.SetFloat(OcclusionFadeId, group.fade);
            occluder.SetPropertyBlock(propertyBlock);
        }
    }

    private void ClearAll()
    {
        foreach (OccluderGroup group in groups)
        {
            if (group.fade <= 0f)
                continue;

            group.fade = 0f;
            Apply(group);
        }
    }

    private void OnDisable()
    {
        ClearAll();
    }

    private void OnDestroy()
    {
        foreach (Material replacement in replacements.Values)
        {
            if (replacement != null)
                Destroy(replacement);
        }

        replacements.Clear();
    }
}

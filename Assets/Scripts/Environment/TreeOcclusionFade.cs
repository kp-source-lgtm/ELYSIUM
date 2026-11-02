using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class TreeOcclusionFade : MonoBehaviour
{
    private const string TreeShaderPrefix = "Polytope Studio/PT_Vegetation_";
    private static readonly int OcclusionFadeId = Shader.PropertyToID("_OcclusionFade");
    private static readonly string[] DisabledScenes = { "BeginningArea", "Area2" };

    [SerializeField] private float fadedAmount = 0.7f;
    [SerializeField] private float fadeSpeed = 5f;
    [SerializeField] private float minimumTreeHeight = 2.5f;
    [SerializeField] private float boundsPadding = 0.4f;
    [SerializeField] private float[] targetHeights = { 0.3f, 1f, 1.8f };
    [SerializeField] private float targetClearance = 0.75f;

    private class TreeRenderer
    {
        public Renderer renderer;
        public float fade;
        public bool occluding;
    }

    private readonly List<TreeRenderer> trees = new List<TreeRenderer>();
    private MaterialPropertyBlock propertyBlock;
    private Transform target;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Install()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        Attach(SceneManager.GetActiveScene());
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        Attach(scene);
    }

    private static void Attach(Scene scene)
    {
        if (System.Array.IndexOf(DisabledScenes, scene.name) >= 0)
            return;

        FixedCameraFollow follow = FindAnyObjectByType<FixedCameraFollow>();
        Camera camera = follow != null ? follow.GetComponent<Camera>() : Camera.main;

        if (camera == null || camera.GetComponent<TreeOcclusionFade>() != null)
            return;

        if (FindAnyObjectByType<PlayerController>() == null)
            return;

        camera.gameObject.AddComponent<TreeOcclusionFade>();
    }

    private void Start()
    {
        propertyBlock = new MaterialPropertyBlock();

        PlayerController player = FindAnyObjectByType<PlayerController>();
        if (player != null)
            target = player.transform;

        CollectTrees();

        if (trees.Count == 0)
            enabled = false;
    }

    private void CollectTrees()
    {
        trees.Clear();

        foreach (Renderer candidate in FindObjectsByType<Renderer>(FindObjectsSortMode.None))
        {
            if (!(candidate is MeshRenderer) || candidate.bounds.size.y < minimumTreeHeight)
                continue;

            if (UsesTreeShader(candidate))
                trees.Add(new TreeRenderer { renderer = candidate });
        }
    }

    private static bool UsesTreeShader(Renderer candidate)
    {
        foreach (Material material in candidate.sharedMaterials)
        {
            if (material == null || material.shader == null)
                continue;

            if (material.shader.name.StartsWith(TreeShaderPrefix) && material.HasProperty(OcclusionFadeId))
                return true;
        }

        return false;
    }

    private void LateUpdate()
    {
        if (target == null || !target.gameObject.activeInHierarchy)
        {
            ClearAll();
            return;
        }

        Vector3 origin = transform.position;

        for (int i = trees.Count - 1; i >= 0; i--)
        {
            TreeRenderer tree = trees[i];

            if (tree.renderer == null)
            {
                trees.RemoveAt(i);
                continue;
            }

            tree.occluding = tree.renderer.enabled && tree.renderer.gameObject.activeInHierarchy && Blocks(tree.renderer.bounds, origin);
            UpdateFade(tree);
        }
    }

    private bool Blocks(Bounds bounds, Vector3 origin)
    {
        bounds.Expand(boundsPadding * 2f);

        foreach (float height in targetHeights)
        {
            Vector3 point = target.position + Vector3.up * height;
            Vector3 toPoint = point - origin;
            float distance = toPoint.magnitude;

            if (distance < 0.01f)
                continue;

            Ray ray = new Ray(origin, toPoint / distance);

            if (bounds.IntersectRay(ray, out float hitDistance) && hitDistance < distance - targetClearance)
                return true;
        }

        return false;
    }

    private void UpdateFade(TreeRenderer tree)
    {
        float goal = tree.occluding ? fadedAmount : 0f;

        if (Mathf.Approximately(tree.fade, goal))
            return;

        tree.fade = Mathf.MoveTowards(tree.fade, goal, fadeSpeed * Time.unscaledDeltaTime);
        Apply(tree);
    }

    private void Apply(TreeRenderer tree)
    {
        tree.renderer.GetPropertyBlock(propertyBlock);
        propertyBlock.SetFloat(OcclusionFadeId, tree.fade);
        tree.renderer.SetPropertyBlock(propertyBlock);
    }

    private void ClearAll()
    {
        foreach (TreeRenderer tree in trees)
        {
            if (tree.renderer == null || tree.fade <= 0f)
                continue;

            tree.fade = 0f;
            Apply(tree);
        }
    }

    private void OnDisable()
    {
        ClearAll();
    }
}

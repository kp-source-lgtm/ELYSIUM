using UnityEngine;

[RequireComponent(typeof(MeshRenderer))]
public class EnemyAttackGlare : MonoBehaviour
{
    [SerializeField] private float startingIntensity = 0.5f;
    [SerializeField] private float peakIntensity = 3f;

    private static readonly int IntensityId = Shader.PropertyToID("_Intensity");

    private MeshRenderer glareRenderer;
    private MaterialPropertyBlock properties;
    private Quaternion fixedRotation;

    private void Awake()
    {
        glareRenderer = GetComponent<MeshRenderer>();
        properties = new MaterialPropertyBlock();
        glareRenderer.localBounds = new Bounds(Vector3.zero, Vector3.one * 2f);
        Hide();
        Camera mainCamera = Camera.main;
        fixedRotation = mainCamera != null ? mainCamera.transform.rotation : transform.rotation;
        transform.rotation = fixedRotation;
    }

    public void SetProgress(float progress)
    {
        if (!isActiveAndEnabled)
            return;

        float easedProgress = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(progress));
        float intensity = Mathf.Lerp(startingIntensity, peakIntensity, easedProgress);

        glareRenderer.GetPropertyBlock(properties);
        properties.SetFloat(IntensityId, intensity);
        glareRenderer.SetPropertyBlock(properties);
        glareRenderer.enabled = true;
    }

    public void Hide()
    {
        if (glareRenderer != null)
            glareRenderer.enabled = false;
    }

    private void LateUpdate()
    {
        transform.rotation = fixedRotation;
    }

    private void OnDisable()
    {
        Hide();
    }
}
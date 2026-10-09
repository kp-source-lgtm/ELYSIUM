using UnityEngine;

[RequireComponent(typeof(MeshRenderer))]
public class EnemyAttackGlare : MonoBehaviour
{
    [SerializeField] private float startingIntensity = 0.5f;
    [SerializeField] private float peakIntensity = 3f;

    private static readonly int IntensityId = Shader.PropertyToID("_Intensity");

    private MeshRenderer glareRenderer;
    private MaterialPropertyBlock properties;
    private Camera viewCamera;
    private Transform anchor;
    private Vector3 anchorOffset;

    private void Awake()
    {
        glareRenderer = GetComponent<MeshRenderer>();
        properties = new MaterialPropertyBlock();
        glareRenderer.localBounds = new Bounds(Vector3.zero, Vector3.one * 2f);
        Hide();
        DetachFromAnchor();
        FaceCamera();
    }

    private void DetachFromAnchor()
    {
        anchor = transform.parent;
        if (anchor == null)
            return;

        anchorOffset = transform.localPosition;
        Vector3 worldScale = transform.lossyScale;
        transform.SetParent(null, true);
        transform.localScale = new Vector3(Mathf.Abs(worldScale.x), Mathf.Abs(worldScale.y), 1f);
    }

    private void FollowAnchor()
    {
        if (anchor == null)
            return;

        transform.position = anchor.TransformPoint(anchorOffset);

        if (!anchor.gameObject.activeInHierarchy)
            Hide();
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
        if (anchor == null && transform.parent == null && anchorOffset != Vector3.zero)
        {
            Destroy(gameObject);
            return;
        }

        FollowAnchor();
        FaceCamera();
    }

    private void FaceCamera()
    {
        if (viewCamera == null)
            viewCamera = Camera.main;

        if (viewCamera != null)
            transform.rotation = viewCamera.transform.rotation;
    }

    private void OnDisable()
    {
        Hide();
    }
}
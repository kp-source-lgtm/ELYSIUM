using UnityEngine;

[ExecuteAlways]
public class BloomBeamPreview : MonoBehaviour
{
    [SerializeField] private Material beamMaterial;
    [SerializeField] private float length = 10f;
    [SerializeField] private float width = 1.6f;

    private LineRenderer lineRenderer;

    private void OnEnable()
    {
        EnsureLineRenderer();
        Apply();
    }

    private void OnValidate()
    {
        lineRenderer = GetComponent<LineRenderer>();
        if (lineRenderer != null)
            Apply();
    }

    private void EnsureLineRenderer()
    {
        lineRenderer = GetComponent<LineRenderer>();
        if (lineRenderer == null)
            lineRenderer = gameObject.AddComponent<LineRenderer>();
    }

    private void Apply()
    {
        if (lineRenderer == null)
            return;

        lineRenderer.useWorldSpace = false;
        lineRenderer.textureMode = LineTextureMode.Stretch;
        lineRenderer.alignment = LineAlignment.View;
        lineRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        lineRenderer.receiveShadows = false;
        lineRenderer.numCapVertices = 4;
        lineRenderer.numCornerVertices = 2;
        lineRenderer.positionCount = 2;
        lineRenderer.SetPosition(0, Vector3.zero);
        lineRenderer.SetPosition(1, Vector3.forward * Mathf.Max(0.1f, length));
        lineRenderer.startWidth = width;
        lineRenderer.endWidth = width * 0.55f;

        if (beamMaterial != null)
            lineRenderer.sharedMaterial = beamMaterial;
    }
}

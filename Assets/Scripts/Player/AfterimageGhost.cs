using UnityEngine;

public class AfterimageGhost : MonoBehaviour
{
    [SerializeField] private float lifetime = 0.3f;

    private Renderer[] ghostRenderers;
    private MeshFilter[] ghostMeshFilters;
    private Material[] ghostMaterials;
    private Color[] startingColors;

    private float elapsedTime;

    public void SetLifetime(float newLifetime)
    {
        lifetime = newLifetime;
    }

    private void Awake()
    {
        ghostRenderers = GetComponentsInChildren<Renderer>();

        ghostMaterials = new Material[ghostRenderers.Length];
        startingColors = new Color[ghostRenderers.Length];
        ghostMeshFilters = GetComponentsInChildren<MeshFilter>();

        for (int i = 0; i < ghostRenderers.Length; i++)
        {
            ghostMaterials[i] = ghostRenderers[i].sharedMaterial;
            startingColors[i] = ghostMaterials[i] != null ? ghostMaterials[i].color : Color.white;
        }
    }

    private void Update()
    {
        elapsedTime += Time.deltaTime;

        float progress = Mathf.Clamp01(elapsedTime / lifetime);

        for (int i = 0; i < ghostMaterials.Length; i++)
        {
            Color fadedColor = startingColors[i];
            fadedColor.a = Mathf.Lerp(startingColors[i].a, 0f, progress);

            if (ghostMaterials[i] != null)
                ghostMaterials[i].color = fadedColor;
        }

        if (elapsedTime >= lifetime)
            Destroy(gameObject);
    }

    private void OnDestroy()
    {
        if (ghostMaterials != null)
        {
            foreach (Material ghostMaterial in ghostMaterials)
            {
                if (ghostMaterial != null)
                    Destroy(ghostMaterial);
            }
        }

        if (ghostMeshFilters != null)
        {
            foreach (MeshFilter ghostMeshFilter in ghostMeshFilters)
            {
                if (ghostMeshFilter != null && ghostMeshFilter.sharedMesh != null)
                    Destroy(ghostMeshFilter.sharedMesh);
            }
        }
    }
}
using UnityEngine;

[ExecuteAlways]
public class RendererTint : MonoBehaviour
{
    [SerializeField] private Color tint = Color.white;
    [SerializeField] [Range(0f, 1f)] private float emissionScale = 0f;
    [SerializeField] private bool emissionMapAsAlbedo = true;

    private static readonly int[] ColorIds = { Shader.PropertyToID("_Color"), Shader.PropertyToID("_BaseColor") };
    private static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");
    private static readonly int EmissionMapId = Shader.PropertyToID("_EmissionMap");
    private static readonly int MainTexId = Shader.PropertyToID("_MainTex");

    public Color Tint
    {
        get => tint;
        set
        {
            tint = value;
            Apply();
        }
    }

    private void OnEnable()
    {
        Apply();
    }

    private void OnValidate()
    {
        Apply();
    }

    private void OnDisable()
    {
        foreach (Renderer r in GetComponentsInChildren<Renderer>(true))
            r.SetPropertyBlock(null);
    }

    public void Apply()
    {
        MaterialPropertyBlock block = new MaterialPropertyBlock();
        foreach (Renderer r in GetComponentsInChildren<Renderer>(true))
        {
            Material[] mats = r.sharedMaterials;
            for (int i = 0; i < mats.Length; i++)
            {
                Material m = mats[i];
                if (m == null)
                    continue;

                block.Clear();
                foreach (int id in ColorIds)
                {
                    if (m.HasProperty(id))
                        block.SetColor(id, m.GetColor(id) * tint);
                }

                if (m.HasProperty(EmissionId))
                    block.SetColor(EmissionId, m.GetColor(EmissionId) * emissionScale);

                if (emissionMapAsAlbedo && m.HasProperty(MainTexId) && m.HasProperty(EmissionMapId))
                {
                    Texture emissionMap = m.GetTexture(EmissionMapId);
                    if (m.GetTexture(MainTexId) == null && emissionMap != null)
                        block.SetTexture(MainTexId, emissionMap);
                }

                r.SetPropertyBlock(block, i);
            }
        }
    }
}

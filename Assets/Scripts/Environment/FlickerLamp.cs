using UnityEngine;

public class FlickerLamp : MonoBehaviour
{
    [SerializeField] private Renderer targetRenderer;
    [SerializeField] private Color emissionColor = new Color(2.4f, 0.9f, 0.15f);
    [SerializeField] private float period = 1.6f;
    [SerializeField] [Range(0.1f, 0.9f)] private float dutyCycle = 0.5f;
    [SerializeField] [Range(0f, 0.5f)] private float jitter = 0.2f;
    [SerializeField] private int materialIndex = 0;

    private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");
    private MaterialPropertyBlock propertyBlock;
    private float phaseOffset;

    public Renderer TargetRenderer
    {
        get => targetRenderer;
        set => targetRenderer = value;
    }

    public Color EmissionColor
    {
        get => emissionColor;
        set => emissionColor = value;
    }

    public float Period
    {
        get => period;
        set => period = value;
    }

    private void Awake()
    {
        if (targetRenderer == null)
            targetRenderer = GetComponent<Renderer>();

        propertyBlock = new MaterialPropertyBlock();

        Vector3 pos = transform.position;
        int seed = (int)(pos.x * 53f + pos.y * 113f + pos.z * 197f) ^ gameObject.GetInstanceID();
        phaseOffset = Mathf.Abs(seed % 1000) * 0.001f * Mathf.Max(0.1f, period);

        if (targetRenderer != null)
        {
            var mats = targetRenderer.sharedMaterials;
            if (materialIndex >= 0 && materialIndex < mats.Length && mats[materialIndex] != null)
            {
                mats[materialIndex].EnableKeyword("_EMISSION");
            }
        }
    }

    private void Update()
    {
        if (targetRenderer == null) return;

        float effectivePeriod = Mathf.Max(0.1f, period);
        float t = Time.time + phaseOffset;
        float jitterNoise = Mathf.PerlinNoise(t * 1.2f, 7.1f) - 0.5f;
        float currentPeriod = effectivePeriod * (1f + jitterNoise * jitter * 2f);

        float cycle = Mathf.Repeat(t, currentPeriod) / currentPeriod;
        float brightness = cycle < dutyCycle ? 1f : 0.03f;

        if (cycle < dutyCycle)
        {
            float sputter = Mathf.PerlinNoise(t * 22f, 13.7f);
            if (sputter < 0.12f)
                brightness *= 0.35f;
        }

        targetRenderer.GetPropertyBlock(propertyBlock, materialIndex);
        propertyBlock.SetColor(EmissionColorId, emissionColor * brightness);
        targetRenderer.SetPropertyBlock(propertyBlock, materialIndex);
    }
}

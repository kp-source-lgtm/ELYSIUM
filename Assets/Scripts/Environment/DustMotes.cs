using UnityEngine;

public class DustMotes : MonoBehaviour
{
    [SerializeField] private Vector3 areaSize = new Vector3(24f, 8f, 24f);
    [SerializeField] private int maxParticles = 300;
    [SerializeField] private Color color = new Color(1f, 0.95f, 0.78f, 0.6f);
    [SerializeField] private Material material;
    [SerializeField] private float minLifetime = 6f;
    [SerializeField] private float maxLifetime = 12f;
    [SerializeField] private float minSpeed = 0.04f;
    [SerializeField] private float maxSpeed = 0.18f;
    [SerializeField] private float minSize = 0.04f;
    [SerializeField] private float maxSize = 0.09f;

    private ParticleSystem particles;

    public Vector3 AreaSize
    {
        get => areaSize;
        set => areaSize = value;
    }

    public int MaxParticles
    {
        get => maxParticles;
        set => maxParticles = value;
    }

    public Color Color
    {
        get => color;
        set => color = value;
    }

    private void Awake()
    {
        particles = GetComponent<ParticleSystem>();
        if (particles == null)
        {
            particles = gameObject.AddComponent<ParticleSystem>();
        }

        particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        ParticleSystem.MainModule main = particles.main;
        main.loop = true;
        main.playOnAwake = false;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startLifetime = new ParticleSystem.MinMaxCurve(minLifetime, maxLifetime);
        main.startSpeed = new ParticleSystem.MinMaxCurve(minSpeed, maxSpeed);
        main.startSize = new ParticleSystem.MinMaxCurve(minSize, maxSize);
        main.startColor = color;
        main.maxParticles = maxParticles;
        main.prewarm = true;

        ParticleSystem.EmissionModule emission = particles.emission;
        emission.rateOverTime = maxParticles / 6f;

        ParticleSystem.ShapeModule shape = particles.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = areaSize;

        ParticleSystem.NoiseModule noise = particles.noise;
        noise.enabled = true;
        noise.strength = 0.35f;
        noise.frequency = 0.25f;
        noise.scrollSpeed = 0.12f;

        ParticleSystem.ColorOverLifetimeModule colorLifetime = particles.colorOverLifetime;
        colorLifetime.enabled = true;
        Gradient gradient = new Gradient();
        gradient.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] {
                new GradientAlphaKey(0f, 0f),
                new GradientAlphaKey(1f, 0.2f),
                new GradientAlphaKey(0.8f, 0.6f),
                new GradientAlphaKey(0f, 1f)
            }
        );
        colorLifetime.color = gradient;

        ParticleSystemRenderer particleRenderer = GetComponent<ParticleSystemRenderer>();
        if (particleRenderer != null)
        {
            particleRenderer.material = material != null ? material : CreateParticleMaterial();
            particleRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            particleRenderer.receiveShadows = false;
        }

        particles.Play();
    }

    private Material CreateParticleMaterial()
    {
        Shader shader = Shader.Find("Legacy Shaders/Particles/Additive");
        if (shader == null)
            shader = Shader.Find("Sprites/Default");

        const int size = 32;
        Texture2D dot = new Texture2D(size, size, TextureFormat.RGBA32, false);
        dot.wrapMode = TextureWrapMode.Clamp;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = (x + 0.5f) / size * 2f - 1f;
                float dy = (y + 0.5f) / size * 2f - 1f;
                float dist = Mathf.Sqrt(dx * dx + dy * dy);
                float a = Mathf.Clamp01(1f - dist);
                a = a * a;
                dot.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        }
        dot.Apply();

        Material created = new Material(shader);
        created.mainTexture = dot;
        if (created.HasProperty("_TintColor"))
            created.SetColor("_TintColor", new Color(0.6f, 0.55f, 0.45f, 0.5f));
        return created;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0.9f, 0.4f, 0.35f);
        Gizmos.DrawWireCube(transform.position, areaSize);
    }
}

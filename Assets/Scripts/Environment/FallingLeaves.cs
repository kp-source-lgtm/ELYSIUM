using UnityEngine;

public class FallingLeaves : MonoBehaviour
{
    [SerializeField] private Vector3 areaSize = new Vector3(16f, 12f, 16f);
    [SerializeField] private int maxParticles = 120;
    [SerializeField] private Color color = new Color(0.85f, 0.95f, 0.45f, 0.9f);
    [SerializeField] private Material material;
    [SerializeField] private float minFallSpeed = 0.4f;
    [SerializeField] private float maxFallSpeed = 0.8f;
    [SerializeField] private float minLifetime = 10f;
    [SerializeField] private float maxLifetime = 18f;
    [SerializeField] private float minSize = 0.18f;
    [SerializeField] private float maxSize = 0.35f;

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
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.05f, 0.2f);
        main.startSize = new ParticleSystem.MinMaxCurve(minSize, maxSize);
        main.startRotation3D = true;
        main.startRotationX = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.startRotationY = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.startRotationZ = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.maxParticles = maxParticles;
        main.prewarm = true;

        Color leafGreen = color;
        Color leafYellow = new Color(Mathf.Min(1f, color.r * 1.15f), color.g * 0.95f, color.b * 0.4f, color.a);
        main.startColor = new ParticleSystem.MinMaxGradient(leafGreen, leafYellow);

        ParticleSystem.EmissionModule emission = particles.emission;
        emission.rateOverTime = maxParticles / ((minLifetime + maxLifetime) * 0.5f);

        ParticleSystem.ShapeModule shape = particles.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = areaSize;

        ParticleSystem.VelocityOverLifetimeModule vel = particles.velocityOverLifetime;
        vel.enabled = true;
        vel.space = ParticleSystemSimulationSpace.World;
        vel.y = new ParticleSystem.MinMaxCurve(-maxFallSpeed, -minFallSpeed);
        vel.x = new ParticleSystem.MinMaxCurve(-0.25f, 0.25f);
        vel.z = new ParticleSystem.MinMaxCurve(-0.25f, 0.25f);

        ParticleSystem.RotationOverLifetimeModule rot = particles.rotationOverLifetime;
        rot.enabled = true;
        rot.separateAxes = true;
        rot.x = new ParticleSystem.MinMaxCurve(-2f, 2f);
        rot.y = new ParticleSystem.MinMaxCurve(-3.5f, 3.5f);
        rot.z = new ParticleSystem.MinMaxCurve(-2.5f, 2.5f);

        ParticleSystem.NoiseModule noise = particles.noise;
        noise.enabled = true;
        noise.strength = 0.35f;
        noise.frequency = 0.22f;
        noise.scrollSpeed = 0.15f;

        ParticleSystem.ColorOverLifetimeModule colorLifetime = particles.colorOverLifetime;
        colorLifetime.enabled = true;
        Gradient gradient = new Gradient();
        gradient.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] {
                new GradientAlphaKey(0f, 0f),
                new GradientAlphaKey(1f, 0.12f),
                new GradientAlphaKey(0.9f, 0.8f),
                new GradientAlphaKey(0f, 1f)
            }
        );
        colorLifetime.color = gradient;

        ParticleSystemRenderer particleRenderer = GetComponent<ParticleSystemRenderer>();
        if (particleRenderer != null)
        {
            particleRenderer.material = material != null ? material : CreateLeafMaterial();
            particleRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            particleRenderer.receiveShadows = false;
        }

        particles.Play();
    }

    private Material CreateLeafMaterial()
    {
        Shader shader = Shader.Find("Legacy Shaders/Particles/Alpha Blended");
        if (shader == null)
            shader = Shader.Find("Sprites/Default");

        const int size = 32;
        Texture2D leafTex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        leafTex.wrapMode = TextureWrapMode.Clamp;

        for (int y = 0; y < size; y++)
        {
            float ny = (y + 0.5f) / size;
            float halfWidth = Mathf.Sin(ny * Mathf.PI) * 0.42f;
            if (ny > 0.75f) halfWidth *= (1f - (ny - 0.75f) / 0.25f * 0.4f);

            for (int x = 0; x < size; x++)
            {
                float nx = (x + 0.5f) / size;
                float distFromCenter = Mathf.Abs(nx - 0.5f);
                float a = distFromCenter <= halfWidth ? 1f : 0f;
                if (halfWidth > 0f && distFromCenter > halfWidth - 0.06f)
                {
                    a = Mathf.Clamp01((halfWidth - distFromCenter) / 0.06f);
                }
                leafTex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        }
        leafTex.Apply();

        Material created = new Material(shader);
        created.mainTexture = leafTex;
        return created;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(0.6f, 1f, 0.3f, 0.35f);
        Gizmos.DrawWireCube(transform.position, areaSize);
    }
}

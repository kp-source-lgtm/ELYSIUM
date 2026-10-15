using UnityEngine;

public class WaterTrickle : MonoBehaviour
{
    [SerializeField] private float height = 6f;
    [SerializeField] private float width = 0.4f;
    [SerializeField] private Color color = new Color(0.75f, 0.94f, 1f, 0.85f);
    [SerializeField] private Material streamMaterial;
    [SerializeField] private Material splashMaterial;

    private ParticleSystem streamParticles;
    private ParticleSystem splashParticles;

    public float Height
    {
        get => height;
        set => height = value;
    }

    public float Width
    {
        get => width;
        set => width = value;
    }

    public Color Color
    {
        get => color;
        set => color = value;
    }

    private void Awake()
    {
        BuildStreamParticles();
        BuildSplashParticles();
    }

    private void BuildStreamParticles()
    {
        GameObject streamGo = new GameObject("WaterStream");
        streamGo.transform.SetParent(transform, false);
        streamParticles = streamGo.AddComponent<ParticleSystem>();
        streamParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        float fallSpeed = Mathf.Sqrt(2f * 9.81f * Mathf.Max(1f, height)) * 0.9f;
        float lifetime = Mathf.Max(0.2f, height / fallSpeed);

        ParticleSystem.MainModule main = streamParticles.main;
        main.loop = true;
        main.playOnAwake = false;
        main.simulationSpace = ParticleSystemSimulationSpace.Local;
        main.startLifetime = lifetime;
        main.startSpeed = fallSpeed;
        main.startSize = new ParticleSystem.MinMaxCurve(width * 0.25f, width * 0.6f);
        main.startColor = color;
        main.maxParticles = 500;
        main.prewarm = true;

        ParticleSystem.EmissionModule emission = streamParticles.emission;
        emission.rateOverTime = 160f;

        ParticleSystem.ShapeModule shape = streamParticles.shape;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = Mathf.Max(0.05f, width * 0.4f);
        shape.rotation = new Vector3(90f, 0f, 0f); // shoot downwards (-Y)

        ParticleSystem.ColorOverLifetimeModule colorLifetime = streamParticles.colorOverLifetime;
        colorLifetime.enabled = true;
        Gradient grad = new Gradient();
        grad.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(0.4f, 0f), new GradientAlphaKey(1f, 0.3f), new GradientAlphaKey(0.8f, 1f) }
        );
        colorLifetime.color = grad;

        ParticleSystemRenderer rend = streamGo.GetComponent<ParticleSystemRenderer>();
        if (rend != null)
        {
            rend.material = streamMaterial != null ? streamMaterial : CreateWaterMaterial(true);
            rend.renderMode = ParticleSystemRenderMode.Stretch;
            rend.lengthScale = 2.5f;
            rend.velocityScale = 0.15f;
            rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            rend.receiveShadows = false;
        }

        streamParticles.Play();
    }

    private void BuildSplashParticles()
    {
        GameObject splashGo = new GameObject("WaterSplash");
        splashGo.transform.SetParent(transform, false);
        splashGo.transform.localPosition = new Vector3(0f, -height, 0f);

        splashParticles = splashGo.AddComponent<ParticleSystem>();
        splashParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        ParticleSystem.MainModule main = splashParticles.main;
        main.loop = true;
        main.playOnAwake = false;
        main.simulationSpace = ParticleSystemSimulationSpace.Local;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.3f, 0.65f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.8f, 2.2f);
        main.startSize = new ParticleSystem.MinMaxCurve(width * 0.3f, width * 0.9f);
        main.startColor = new Color(color.r, color.g, color.b, color.a * 0.75f);
        main.gravityModifier = 1.2f;
        main.maxParticles = 300;
        main.prewarm = true;

        ParticleSystem.EmissionModule emission = splashParticles.emission;
        emission.rateOverTime = 120f;

        ParticleSystem.ShapeModule shape = splashParticles.shape;
        shape.shapeType = ParticleSystemShapeType.Hemisphere;
        shape.radius = Mathf.Max(0.1f, width * 0.8f);
        shape.rotation = new Vector3(-90f, 0f, 0f); // splash upward

        ParticleSystem.ColorOverLifetimeModule colorLifetime = splashParticles.colorOverLifetime;
        colorLifetime.enabled = true;
        Gradient grad = new Gradient();
        grad.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(0.8f, 0f), new GradientAlphaKey(0f, 1f) }
        );
        colorLifetime.color = grad;

        ParticleSystemRenderer rend = splashGo.GetComponent<ParticleSystemRenderer>();
        if (rend != null)
        {
            rend.material = splashMaterial != null ? splashMaterial : CreateWaterMaterial(false);
            rend.renderMode = ParticleSystemRenderMode.Billboard;
            rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            rend.receiveShadows = false;
        }

        splashParticles.Play();
    }

    private Material CreateWaterMaterial(bool additive)
    {
        Shader shader = Shader.Find(additive ? "Legacy Shaders/Particles/Additive" : "Legacy Shaders/Particles/Alpha Blended");
        if (shader == null)
            shader = Shader.Find("Sprites/Default");

        const int size = 32;
        Texture2D droplet = new Texture2D(size, size, TextureFormat.RGBA32, false);
        droplet.wrapMode = TextureWrapMode.Clamp;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = (x + 0.5f) / size * 2f - 1f;
                float dy = (y + 0.5f) / size * 2f - 1f;
                float dist = Mathf.Sqrt(dx * dx + dy * dy);
                float a = Mathf.Clamp01(1f - dist);
                a = a * a;
                droplet.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        }
        droplet.Apply();

        Material mat = new Material(shader);
        mat.mainTexture = droplet;
        return mat;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(0.3f, 0.8f, 1f, 0.7f);
        Vector3 top = transform.position;
        Vector3 bottom = transform.position - transform.up * height;
        Gizmos.DrawLine(top, bottom);
        Gizmos.DrawWireSphere(top, width * 0.5f);
        Gizmos.DrawWireSphere(bottom, width);
    }
}

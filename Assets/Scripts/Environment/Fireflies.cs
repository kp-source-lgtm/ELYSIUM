using UnityEngine;

public class Fireflies : MonoBehaviour
{
    [SerializeField] private Transform player;
    [SerializeField] private Material material;
    [SerializeField] private int maxParticles = 60;
    [SerializeField] private Vector3 areaSize = new Vector3(36f, 2.5f, 36f);
    [SerializeField] private Color color = new Color(0.75f, 1f, 0.45f, 1f);
    [SerializeField, Range(0f, 1f)] private float lightRatio = 0.25f;
    [SerializeField] private int maxLights = 10;
    [SerializeField] private float lightRange = 3f;
    [SerializeField] private float lightIntensity = 1.5f;

    private ParticleSystem particles;
    private Transform emitter;

    private void Awake()
    {
        if (player == null)
        {
            PlayerController playerController = FindAnyObjectByType<PlayerController>();
            if (playerController != null)
                player = playerController.transform;
        }

        GameObject emitterObject = new GameObject("Fireflies");
        emitter = emitterObject.transform;
        particles = emitterObject.AddComponent<ParticleSystem>();
        particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        ParticleSystem.MainModule main = particles.main;
        main.loop = true;
        main.playOnAwake = false;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startLifetime = new ParticleSystem.MinMaxCurve(6f, 10f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.05f, 0.3f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.16f);
        main.startColor = color;
        main.maxParticles = maxParticles;
        main.prewarm = true;

        ParticleSystem.EmissionModule emission = particles.emission;
        emission.rateOverTime = maxParticles / 8f;

        ParticleSystem.ShapeModule shape = particles.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = areaSize;
        shape.position = new Vector3(0f, areaSize.y * 0.5f + 0.3f, 0f);

        ParticleSystem.NoiseModule noise = particles.noise;
        noise.enabled = true;
        noise.strength = 0.6f;
        noise.frequency = 0.3f;
        noise.scrollSpeed = 0.2f;

        ParticleSystem.ColorOverLifetimeModule fade = particles.colorOverLifetime;
        fade.enabled = true;
        Gradient gradient = new Gradient();
        gradient.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.2f), new GradientAlphaKey(0.3f, 0.5f),
                    new GradientAlphaKey(1f, 0.75f), new GradientAlphaKey(0f, 1f) });
        fade.color = gradient;

        ParticleSystemRenderer particleRenderer = emitterObject.GetComponent<ParticleSystemRenderer>();
        particleRenderer.material = material != null ? material : CreateMaterial();
        particleRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        particleRenderer.receiveShadows = false;

        if (lightRatio > 0f && maxLights > 0)
        {
            GameObject lightTemplate = new GameObject("FireflyLight");
            lightTemplate.transform.SetParent(emitter, false);
            Light pointLight = lightTemplate.AddComponent<Light>();
            pointLight.type = LightType.Point;
            pointLight.range = lightRange;
            pointLight.intensity = lightIntensity;
            pointLight.color = color;
            pointLight.shadows = LightShadows.None;
            lightTemplate.SetActive(false);

            ParticleSystem.LightsModule lights = particles.lights;
            lights.enabled = true;
            lights.light = pointLight;
            lights.ratio = lightRatio;
            lights.maxLights = maxLights;
            lights.useParticleColor = true;
            lights.sizeAffectsRange = false;
            lights.alphaAffectsIntensity = true;
        }

        MoveToPlayer();
        particles.Play();
    }

    private void LateUpdate()
    {
        MoveToPlayer();
    }

    private void MoveToPlayer()
    {
        if (player != null)
            emitter.position = player.position;
    }

    private Material CreateMaterial()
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
                float a = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy));
                a *= a;
                dot.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        }
        dot.Apply();

        Material created = new Material(shader);
        created.mainTexture = dot;
        if (created.HasProperty("_TintColor"))
            created.SetColor("_TintColor", new Color(0.5f, 0.5f, 0.5f, 0.5f));
        return created;
    }

    private void OnDestroy()
    {
        if (emitter != null)
            Destroy(emitter.gameObject);
    }
}

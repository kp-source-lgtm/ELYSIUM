using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// A falling octahedron shard: a ground telegraph fills up over fallDelay, the shard lands
// exactly when it is full, and anything (the player) inside the radius takes damage.
public class BossMeteor : MonoBehaviour
{
    private const float DropHeight = 14f;
    private const float ShardSize = 0.7f;
    private const float LandHeight = 0.35f;
    private const float GroundOffset = 0.03f;
    private const float SpinSpeed = 540f;
    private const float StepFps = 12f;

    private const float ImpactDuration = 0.7f;
    private const float ImpactFadeDuration = 0.3f;
    private const float ShockDuration = 0.35f;
    private const float FlashDuration = 0.25f;
    private const float FlashIntensity = 8f;
    private const float DebrisDuration = 0.6f;

    private static readonly Color AreaColor = new Color(1f, 0.22f, 0.05f, 0.16f);
    private static readonly Color FillColor = new Color(1f, 0.3f, 0.06f, 0.42f);
    private static readonly Color EdgeColor = new Color(1f, 0.62f, 0.22f, 0.95f);
    private static readonly Color ImpactFillColor = new Color(1f, 0.85f, 0.55f, 0.85f);

    private readonly List<Object> ownedAssets = new List<Object>();

    private Vector3 target;
    private float radius;
    private float fallDelay;
    private int damage;
    private Health owner;

    private float elapsed;
    private float impactElapsed;
    private bool impacted;

    private Transform shard;
    private Transform fill;
    private Transform shockRing;
    private Material areaMaterial;
    private Material fillMaterial;
    private Material edgeMaterial;
    private Material shockMaterial;
    private Mesh shardMesh;
    private Material shardMaterial;
    private TrailRenderer trail;
    private Light flash;
    private BossAttackFx.DebrisBurst debris;
    private Quaternion spinAxis;

    public static BossMeteor Spawn(Vector3 target, float radius, float fallDelay, int damage, Health owner)
    {
        GameObject root = new GameObject("BossMeteor");
        root.transform.position = target + Vector3.up * GroundOffset;

        BossMeteor meteor = root.AddComponent<BossMeteor>();
        meteor.target = target;
        meteor.radius = Mathf.Max(radius, 0.1f);
        meteor.fallDelay = Mathf.Max(fallDelay, 0.05f);
        meteor.damage = damage;
        meteor.owner = owner;
        meteor.Build();
        return meteor;
    }

    private void Build()
    {
        Mesh disc = Own(BossAttackFx.CreateDiscMesh(48));
        Mesh ring = Own(BossAttackFx.CreateRingMesh(48, 0.93f));
        Mesh shockMesh = Own(BossAttackFx.CreateRingMesh(48, 0.82f));

        areaMaterial = Own(BossAttackFx.CreateMaterial(AreaColor, 3000));
        fillMaterial = Own(BossAttackFx.CreateMaterial(FillColor, 3001));
        edgeMaterial = Own(BossAttackFx.CreateMaterial(EdgeColor, 3002));
        shockMaterial = Own(BossAttackFx.CreateMaterial(EdgeColor, 3003));

        Transform area = BossAttackFx.CreateMeshObject("Area", transform, disc, areaMaterial).transform;
        area.localScale = new Vector3(radius, 1f, radius);

        fill = BossAttackFx.CreateMeshObject("Fill", transform, disc, fillMaterial).transform;
        fill.localPosition = Vector3.up * 0.005f;
        fill.localScale = Vector3.zero;

        Transform edge = BossAttackFx.CreateMeshObject("Edge", transform, ring, edgeMaterial).transform;
        edge.localPosition = Vector3.up * 0.01f;
        edge.localScale = new Vector3(radius, 1f, radius);

        shockRing = BossAttackFx.CreateMeshObject("Shockwave", transform, shockMesh, shockMaterial).transform;
        shockRing.localPosition = Vector3.up * 0.015f;
        shockRing.gameObject.SetActive(false);

        shardMesh = Own(BossAttackFx.CreateOctahedronMesh(ShardSize, 1.35f));
        shardMaterial = Own(BossAttackFx.CreateSolidMaterial(Color.white));
        GameObject shardObject = BossAttackFx.CreateMeshObject("Shard", transform, shardMesh, shardMaterial);
        shard = shardObject.transform;
        shard.position = target + Vector3.up * DropHeight;
        spinAxis = Quaternion.Euler(Random.Range(-25f, 25f), Random.Range(0f, 360f), Random.Range(-25f, 25f));

        Material trailMaterial = Own(BossAttackFx.CreateMaterial(Color.white, 3005));
        trail = BossAttackFx.AddTrail(shardObject, trailMaterial, BossAttackFx.GlowColor, 0.55f, 0.3f);

        UpdateTelegraph(0f);
    }

    private void Update()
    {
        if (!impacted)
            UpdateFalling();
        else
            UpdateImpact();
    }

    private void UpdateFalling()
    {
        elapsed += Time.deltaTime;
        float progress = Mathf.Clamp01(elapsed / fallDelay);

        UpdateTelegraph(progress);

        // Accelerating fall that reaches the ground exactly at fallDelay.
        float height = Mathf.Lerp(DropHeight, LandHeight, progress * progress);
        shard.position = target + Vector3.up * height;

        float steppedTime = BossAttackFx.Stepped(elapsed, StepFps);
        shard.rotation = spinAxis * Quaternion.Euler(0f, steppedTime * SpinSpeed, steppedTime * SpinSpeed * 0.35f);

        if (progress >= 1f)
            Impact();
    }

    private void UpdateTelegraph(float progress)
    {
        float fillRadius = radius * progress;
        fill.localScale = new Vector3(fillRadius, 1f, fillRadius);

        Color area = AreaColor;
        area.a = Mathf.Lerp(AreaColor.a, AreaColor.a * 1.8f, progress);
        areaMaterial.color = area;

        // The edge ring blinks in stepped beats that speed up as the shard closes in.
        float blinkRate = Mathf.Lerp(3f, 14f, progress * progress);
        bool blinkOn = Mathf.FloorToInt(elapsed * blinkRate) % 2 == 0;
        Color edge = EdgeColor;
        edge.a = blinkOn ? EdgeColor.a : EdgeColor.a * 0.45f;
        edgeMaterial.color = edge;
    }

    private void Impact()
    {
        impacted = true;

        shard.gameObject.SetActive(false);
        if (trail != null)
            trail.emitting = false;

        ApplyDamage();

        FixedCameraFollow cameraFollow = FindFirstObjectByType<FixedCameraFollow>();
        if (cameraFollow != null)
            cameraFollow.Shake(0.15f, 0.2f);

        fill.localScale = new Vector3(radius, 1f, radius);
        fillMaterial.color = ImpactFillColor;
        shockRing.gameObject.SetActive(true);

        flash = BossAttackFx.CreateLight(transform, Vector3.up * 1f, BossAttackFx.GlowColor, Mathf.Max(4f, radius * 2.5f), FlashIntensity);

        debris = new BossAttackFx.DebrisBurst(transform, target + Vector3.up * LandHeight, Random.Range(6, 11),
            shardMesh, shardMaterial, 0.32f, 3.5f, 7f, 3f, 6.5f, DebrisDuration, target.y + 0.05f);
    }

    private void ApplyDamage()
    {
        PlayerController player = FindAnyObjectByType<PlayerController>();
        if (player == null)
            return;

        Vector3 offset = player.transform.position - target;
        offset.y = 0f;
        if (offset.magnitude > radius)
            return;

        Health playerHealth = player.GetComponent<Health>();
        if (playerHealth == null || playerHealth == owner)
            return;

        PlayerParry parry = player.GetComponent<PlayerParry>();
        if (parry != null && parry.IsParrying)
            return;

        playerHealth.TakeDamage(damage);
    }

    private void UpdateImpact()
    {
        impactElapsed += Time.deltaTime;

        float fade = 1f - Mathf.Clamp01(impactElapsed / ImpactFadeDuration);
        SetAlpha(fillMaterial, ImpactFillColor, fade);
        SetAlpha(areaMaterial, AreaColor, fade);
        SetAlpha(edgeMaterial, EdgeColor, fade);

        float shock = Mathf.Clamp01(impactElapsed / ShockDuration);
        float shockEase = 1f - (1f - shock) * (1f - shock);
        float shockRadius = Mathf.Lerp(radius * 0.5f, radius * 1.6f, shockEase);
        shockRing.localScale = new Vector3(shockRadius, 1f, shockRadius);
        SetAlpha(shockMaterial, EdgeColor, 1f - shock);

        if (flash != null)
            flash.intensity = FlashIntensity * (1f - Mathf.Clamp01(impactElapsed / FlashDuration));

        if (debris != null)
            debris.Update(Time.deltaTime);

        if (impactElapsed >= ImpactDuration)
            Destroy(gameObject);
    }

    private static void SetAlpha(Material material, Color baseColor, float alphaScale)
    {
        Color color = baseColor;
        color.a = baseColor.a * alphaScale;
        material.color = color;
    }

    private T Own<T>(T asset) where T : Object
    {
        ownedAssets.Add(asset);
        return asset;
    }

    private void OnDestroy()
    {
        foreach (Object asset in ownedAssets)
        {
            if (asset != null)
                Destroy(asset);
        }

        ownedAssets.Clear();
    }
}

// Procedural building blocks shared by the boss's spawned attacks (BossMeteor, BossSeeker).
// Everything uses Sprites/Default: unlit, transparent, vertex-coloured, so the shapes read
// as glowing without needing lighting or external assets.
internal static class BossAttackFx
{
    public static readonly Color GlowColor = new Color(1f, 0.5f, 0.12f);

    private static readonly Color ShardHot = new Color(1f, 0.93f, 0.62f);
    private static readonly Color ShardMid = new Color(1f, 0.55f, 0.14f);
    private static readonly Color ShardDeep = new Color(0.62f, 0.16f, 0.03f);
    private static readonly Vector3 FacetLight = new Vector3(0.35f, 1f, -0.45f).normalized;

    public static float Stepped(float time, float fps)
    {
        return Mathf.Floor(time * fps) / fps;
    }

    public static Material CreateMaterial(Color color, int renderQueue)
    {
        Shader shader = Shader.Find("Sprites/Default");
        if (shader == null)
            shader = Shader.Find("Unlit/Color");

        Material material = new Material(shader);
        material.color = color;
        material.renderQueue = renderQueue;
        return material;
    }

    // Opaque, depth-writing, back-face-culled, vertex-coloured unlit material for solid shapes.
    // Hidden/Internal-Colored is always present in builds (it backs GL/Gizmo drawing).
    public static Material CreateSolidMaterial(Color color)
    {
        Shader shader = Shader.Find("Hidden/Internal-Colored");
        if (shader == null)
            return CreateMaterial(color, 3010);

        Material material = new Material(shader);
        material.SetInt("_SrcBlend", (int)BlendMode.One);
        material.SetInt("_DstBlend", (int)BlendMode.Zero);
        material.SetInt("_Cull", (int)CullMode.Back);
        material.SetInt("_ZWrite", 1);
        material.color = color;
        material.renderQueue = (int)RenderQueue.Geometry;
        return material;
    }

    public static GameObject CreateMeshObject(string objectName, Transform parent, Mesh mesh, Material material)
    {
        GameObject meshObject = new GameObject(objectName);
        meshObject.transform.SetParent(parent, false);
        meshObject.AddComponent<MeshFilter>().sharedMesh = mesh;

        MeshRenderer meshRenderer = meshObject.AddComponent<MeshRenderer>();
        meshRenderer.sharedMaterial = material;
        meshRenderer.shadowCastingMode = ShadowCastingMode.Off;
        meshRenderer.receiveShadows = false;
        meshRenderer.lightProbeUsage = LightProbeUsage.Off;
        meshRenderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
        return meshObject;
    }

    // Flat-shaded octahedron (8 faces, unshared vertices). The facet shading is baked into
    // vertex colours so faces stay distinct under an unlit shader.
    public static Mesh CreateOctahedronMesh(float size, float verticalStretch)
    {
        float half = size * 0.5f;
        Vector3[] tips =
        {
            new Vector3(half, 0f, 0f), new Vector3(-half, 0f, 0f),
            new Vector3(0f, half * verticalStretch, 0f), new Vector3(0f, -half * verticalStretch, 0f),
            new Vector3(0f, 0f, half), new Vector3(0f, 0f, -half)
        };

        Vector3[] vertices = new Vector3[24];
        Color[] colors = new Color[24];
        int[] triangles = new int[24];
        int index = 0;

        for (int sx = 0; sx < 2; sx++)
        for (int sy = 2; sy < 4; sy++)
        for (int sz = 4; sz < 6; sz++)
        {
            Vector3 a = tips[sx];
            Vector3 b = tips[sy];
            Vector3 c = tips[sz];
            Vector3 normal = Vector3.Cross(b - a, c - a);
            if (Vector3.Dot(normal, a + b + c) < 0f)
            {
                (b, c) = (c, b);
                normal = -normal;
            }

            float light = Vector3.Dot(normal.normalized, FacetLight) * 0.5f + 0.5f;
            Color faceColor = light > 0.5f
                ? Color.Lerp(ShardMid, ShardHot, (light - 0.5f) * 2f)
                : Color.Lerp(ShardDeep, ShardMid, light * 2f);

            vertices[index] = a;
            vertices[index + 1] = b;
            vertices[index + 2] = c;
            for (int i = 0; i < 3; i++)
            {
                colors[index + i] = faceColor;
                triangles[index + i] = index + i;
            }

            index += 3;
        }

        Mesh mesh = new Mesh { name = "BossShard" };
        mesh.vertices = vertices;
        mesh.colors = colors;
        mesh.triangles = triangles;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    // Unit-radius flat disc in the XZ plane, slightly more opaque at the rim.
    public static Mesh CreateDiscMesh(int segments)
    {
        Vector3[] vertices = new Vector3[segments + 1];
        Color[] colors = new Color[segments + 1];
        int[] triangles = new int[segments * 3];

        vertices[0] = Vector3.zero;
        colors[0] = new Color(1f, 1f, 1f, 0.55f);

        for (int i = 0; i < segments; i++)
        {
            float angle = i * Mathf.PI * 2f / segments;
            vertices[i + 1] = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
            colors[i + 1] = Color.white;

            int next = (i + 1) % segments;
            triangles[i * 3] = 0;
            triangles[i * 3 + 1] = next + 1;
            triangles[i * 3 + 2] = i + 1;
        }

        Mesh mesh = new Mesh { name = "BossDisc" };
        mesh.vertices = vertices;
        mesh.colors = colors;
        mesh.triangles = triangles;
        mesh.RecalculateBounds();
        return mesh;
    }

    // Unit-outer-radius flat ring in the XZ plane.
    public static Mesh CreateRingMesh(int segments, float innerRatio)
    {
        Vector3[] vertices = new Vector3[segments * 2];
        int[] triangles = new int[segments * 6];

        for (int i = 0; i < segments; i++)
        {
            float angle = i * Mathf.PI * 2f / segments;
            Vector3 direction = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
            vertices[i * 2] = direction;
            vertices[i * 2 + 1] = direction * innerRatio;

            int next = (i + 1) % segments;
            int t = i * 6;
            triangles[t] = i * 2;
            triangles[t + 1] = i * 2 + 1;
            triangles[t + 2] = next * 2;
            triangles[t + 3] = next * 2;
            triangles[t + 4] = i * 2 + 1;
            triangles[t + 5] = next * 2 + 1;
        }

        Mesh mesh = new Mesh { name = "BossRing" };
        mesh.vertices = vertices;
        mesh.triangles = triangles;
        mesh.RecalculateBounds();
        return mesh;
    }

    public static TrailRenderer AddTrail(GameObject target, Material material, Color color, float width, float time)
    {
        TrailRenderer trail = target.AddComponent<TrailRenderer>();
        trail.sharedMaterial = material;
        trail.time = time;
        trail.minVertexDistance = 0.05f;
        trail.numCapVertices = 2;
        trail.widthCurve = AnimationCurve.Linear(0f, width, 1f, 0f);
        trail.shadowCastingMode = ShadowCastingMode.Off;
        trail.receiveShadows = false;
        SetTrailColor(trail, color);
        return trail;
    }

    public static void SetTrailColor(TrailRenderer trail, Color color)
    {
        Gradient gradient = new Gradient();
        gradient.SetKeys(
            new[] { new GradientColorKey(Color.Lerp(color, Color.white, 0.35f), 0f), new GradientColorKey(color, 1f) },
            new[] { new GradientAlphaKey(0.9f, 0f), new GradientAlphaKey(0f, 1f) });
        trail.colorGradient = gradient;
    }

    public static Light CreateLight(Transform parent, Vector3 localPosition, Color color, float range, float intensity)
    {
        GameObject lightObject = new GameObject("Light");
        lightObject.transform.SetParent(parent, false);
        lightObject.transform.localPosition = localPosition;

        Light light = lightObject.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = color;
        light.range = range;
        light.intensity = intensity;
        light.shadows = LightShadows.None;
        return light;
    }

    // Small shards that fly out, tumble in stepped increments, fall and shrink away.
    // Pieces are children of the given parent, so destroying the parent cleans them up.
    public sealed class DebrisBurst
    {
        private const float Gravity = 20f;
        private const float StepFps = 15f;

        private readonly Transform[] pieces;
        private readonly Vector3[] velocities;
        private readonly Vector3[] spins;
        private readonly float startScale;
        private readonly float duration;
        private readonly float groundY;
        private float elapsed;
        private int lastStep;

        public DebrisBurst(Transform parent, Vector3 origin, int count, Mesh mesh, Material material, float scale,
            float minSpeed, float maxSpeed, float minUp, float maxUp, float lifetime, float floorY)
        {
            pieces = new Transform[count];
            velocities = new Vector3[count];
            spins = new Vector3[count];
            startScale = scale;
            duration = Mathf.Max(lifetime, 0.01f);
            groundY = floorY;

            float angleOffset = Random.Range(0f, 360f);
            for (int i = 0; i < count; i++)
            {
                Transform piece = CreateMeshObject("Debris", parent, mesh, material).transform;
                piece.position = origin;
                piece.rotation = Random.rotation;
                piece.localScale = Vector3.one * scale;
                pieces[i] = piece;

                float angle = (angleOffset + i * 360f / count + Random.Range(-15f, 15f)) * Mathf.Deg2Rad;
                Vector3 outward = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                velocities[i] = outward * Random.Range(minSpeed, maxSpeed) + Vector3.up * Random.Range(minUp, maxUp);
                spins[i] = Random.onUnitSphere * Random.Range(360f, 900f);
            }
        }

        public bool Update(float deltaTime)
        {
            elapsed += deltaTime;
            float life = Mathf.Clamp01(elapsed / duration);
            float scale = startScale * (1f - life * life);
            // Tumble in stepped increments for the PS1-style choppy motion.
            int step = Mathf.FloorToInt(elapsed * StepFps);
            float spinStep = (step - lastStep) / StepFps;
            lastStep = step;

            for (int i = 0; i < pieces.Length; i++)
            {
                Transform piece = pieces[i];
                if (piece == null)
                    continue;

                velocities[i].y -= Gravity * deltaTime;
                Vector3 position = piece.position + velocities[i] * deltaTime;
                if (position.y < groundY)
                {
                    position.y = groundY;
                    velocities[i].y = Mathf.Abs(velocities[i].y) * 0.3f;
                    velocities[i].x *= 0.6f;
                    velocities[i].z *= 0.6f;
                }

                piece.position = position;
                if (spinStep > 0f)
                    piece.Rotate(spins[i] * spinStep, Space.World);
                piece.localScale = Vector3.one * Mathf.Max(scale, 0f);
                piece.gameObject.SetActive(life < 1f);
            }

            return life < 1f;
        }
    }
}

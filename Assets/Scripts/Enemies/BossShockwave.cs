using UnityEngine;

// BossShockwave - an expanding ring of molten energy that rolls outward along the ground from the boss.
//
// The ring is a flat glowing band (~0.6 wide) with a short glowing wall standing on its leading edge,
// so it reads clearly from the isometric camera. It can have a GAP: a wedge of the ring that is missing,
// which the player escapes through. With no gap the player has to dodge-roll through it (i-frames are
// handled by Health).
//
// The mesh is rebuilt every frame from preallocated arrays so the band keeps a constant world width
// as the radius grows. Arc segments only cover the solid part of the ring, so the gap edges are exact.
//
// Usage: BossShockwave.Spawn(center, maxRadius, speed, damage, gapAngle, gapDirectionDegrees, owner);
//   gapDirectionDegrees is a world yaw: 0 = +Z, 90 = +X.
public class BossShockwave : MonoBehaviour
{
    private const int Segments = 96;
    private const float BandWidth = 0.6f;
    private const float DamageHalfWidth = 0.45f;
    private const float WallHeight = 0.5f;
    private const float GroundOffset = 0.05f;
    private const float FadeDuration = 0.35f;

    private static readonly int FadeId = Shader.PropertyToID("_Fade");
    private static readonly int LifeId = Shader.PropertyToID("_Life");
    private static readonly int RadiusId = Shader.PropertyToID("_Radius");
    private static readonly int GapCenterId = Shader.PropertyToID("_GapCenter");
    private static readonly int GapHalfId = Shader.PropertyToID("_GapHalf");

    private float maxRadius;
    private float speed;
    private int damage;
    private float gapAngle;
    private float gapDirection;
    private Health owner;

    private float radius;
    private float age;
    private float fadeTimer;
    private bool fading;
    private bool hasHit;

    private Mesh mesh;
    private Material material;
    private Light glowLight;
    private Vector3[] vertices;
    private float[] segmentAngles; // radians, world yaw (0 = +Z)

    private PlayerController player;
    private Health playerHealth;
    private PlayerParry playerParry;

    public static BossShockwave Spawn(Vector3 center, float maxRadius, float speed, int damage,
        float gapAngle, float gapDirectionDegrees, Health owner)
    {
        GameObject go = new GameObject("BossShockwave");
        go.transform.position = new Vector3(center.x, center.y + GroundOffset, center.z);

        BossShockwave wave = go.AddComponent<BossShockwave>();
        wave.maxRadius = Mathf.Max(0.5f, maxRadius);
        wave.speed = Mathf.Max(0.01f, speed);
        wave.damage = damage;
        wave.gapAngle = Mathf.Clamp(gapAngle, 0f, 350f);
        wave.gapDirection = gapDirectionDegrees;
        wave.owner = owner;
        wave.Build();

        FixedCameraFollow cam = FindFirstObjectByType<FixedCameraFollow>();
        if (cam != null)
            cam.Shake(0.25f, 0.25f);

        return wave;
    }

    private void Build()
    {
        // arc covered by the solid part of the ring
        float startDeg, spanDeg;
        if (gapAngle > 0f)
        {
            startDeg = gapDirection + gapAngle * 0.5f;
            spanDeg = 360f - gapAngle;
        }
        else
        {
            startDeg = 0f;
            spanDeg = 360f;
        }

        int segs = Mathf.Max(4, Mathf.CeilToInt(Segments * spanDeg / 360f));
        int ringCount = segs + 1;
        segmentAngles = new float[ringCount];

        // per boundary: 2 floor verts (inner, outer) + 2 wall verts (base, top)
        vertices = new Vector3[ringCount * 4];
        Vector2[] uvs = new Vector2[ringCount * 4];
        Color[] colors = new Color[ringCount * 4];
        int[] triangles = new int[segs * 12];

        for (int i = 0; i < ringCount; i++)
        {
            float deg = startDeg + spanDeg * i / segs;
            segmentAngles[i] = deg * Mathf.Deg2Rad;
            float u = deg / 360f; // may exceed 1; shader wraps with frac

            int f = i * 2;
            int w = ringCount * 2 + i * 2;
            uvs[f] = new Vector2(u, 0f);
            uvs[f + 1] = new Vector2(u, 1f);
            uvs[w] = new Vector2(u, 0f);
            uvs[w + 1] = new Vector2(u, 1f);
            colors[f] = colors[f + 1] = new Color(0f, 0f, 0f, 1f); // floor
            colors[w] = colors[w + 1] = new Color(1f, 0f, 0f, 1f); // wall
        }

        int t = 0;
        for (int i = 0; i < segs; i++)
        {
            int a = i * 2, b = a + 1, c = a + 2, d = a + 3;
            triangles[t++] = a; triangles[t++] = b; triangles[t++] = d;
            triangles[t++] = a; triangles[t++] = d; triangles[t++] = c;

            int wa = ringCount * 2 + i * 2, wb = wa + 1, wc = wa + 2, wd = wa + 3;
            triangles[t++] = wa; triangles[t++] = wb; triangles[t++] = wd;
            triangles[t++] = wa; triangles[t++] = wd; triangles[t++] = wc;
        }

        mesh = new Mesh { name = "BossShockwaveRing" };
        mesh.MarkDynamic();
        UpdateVertices(0.01f);
        mesh.vertices = vertices;
        mesh.uv = uvs;
        mesh.colors = colors;
        mesh.triangles = triangles;

        gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
        MeshRenderer meshRenderer = gameObject.AddComponent<MeshRenderer>();
        meshRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        meshRenderer.receiveShadows = false;

        Material template = Resources.Load<Material>("BossShockwave");
        if (template != null)
            material = new Material(template);
        else
        {
            Shader shader = Shader.Find("LateBloomers/BossShockwave");
            material = new Material(shader != null ? shader : Shader.Find("Sprites/Default"));
        }
        meshRenderer.sharedMaterial = material;

        material.SetFloat(FadeId, 0f);
        material.SetFloat(LifeId, 0f);
        material.SetFloat(GapCenterId, Mathf.Repeat(gapDirection / 360f, 1f));
        material.SetFloat(GapHalfId, gapAngle > 0f ? gapAngle * 0.5f / 360f : 0f);

        glowLight = gameObject.AddComponent<Light>();
        glowLight.type = LightType.Point;
        glowLight.color = new Color(1f, 0.5f, 0.12f);
        glowLight.intensity = 4f;
        glowLight.range = 2f;
        glowLight.shadows = LightShadows.None;
    }

    private void UpdateVertices(float r)
    {
        float inner = Mathf.Max(0f, r - BandWidth * 0.5f);
        float outer = r + BandWidth * 0.5f;
        float wallR = r + BandWidth * 0.35f;
        int ringCount = segmentAngles.Length;

        for (int i = 0; i < ringCount; i++)
        {
            float s = Mathf.Sin(segmentAngles[i]);
            float c = Mathf.Cos(segmentAngles[i]);
            int f = i * 2;
            int w = ringCount * 2 + i * 2;
            vertices[f] = new Vector3(s * inner, 0f, c * inner);
            vertices[f + 1] = new Vector3(s * outer, 0f, c * outer);
            vertices[w] = new Vector3(s * wallR, 0f, c * wallR);
            vertices[w + 1] = new Vector3(s * wallR, WallHeight, c * wallR);
        }
    }

    private void Update()
    {
        float dt = Time.deltaTime;
        age += dt;

        if (!fading)
        {
            radius += speed * dt;
            if (radius >= maxRadius)
            {
                radius = maxRadius;
                fading = true;
            }
        }
        else
        {
            fadeTimer += dt;
        }

        float fade = fading ? Mathf.Clamp01(fadeTimer / FadeDuration) : 0f;

        UpdateVertices(radius);
        mesh.vertices = vertices;
        float extent = radius + BandWidth;
        mesh.bounds = new Bounds(new Vector3(0f, WallHeight * 0.5f, 0f),
            new Vector3(extent * 2f, WallHeight + 0.2f, extent * 2f));

        material.SetFloat(RadiusId, radius);
        material.SetFloat(LifeId, Mathf.Clamp01(radius / maxRadius));
        material.SetFloat(FadeId, fade);

        if (glowLight != null)
        {
            glowLight.range = radius + 3f;
            glowLight.intensity = Mathf.Lerp(5f, 1.5f, radius / maxRadius) * (1f - fade);
        }

        if (!hasHit && fade < 0.5f)
            CheckHit();

        if (fading && fadeTimer >= FadeDuration)
            Destroy(gameObject);
    }

    private void CheckHit()
    {
        if (player == null)
        {
            player = FindAnyObjectByType<PlayerController>();
            if (player == null)
                return;
            playerHealth = player.GetComponent<Health>();
            playerParry = player.GetComponent<PlayerParry>();
        }

        if (playerHealth == null || playerHealth == owner)
            return;

        Vector3 center = transform.position;
        Vector3 playerPos = player.transform.position;
        float dx = playerPos.x - center.x;
        float dz = playerPos.z - center.z;
        float dist = Mathf.Sqrt(dx * dx + dz * dz);

        if (Mathf.Abs(dist - radius) >= DamageHalfWidth)
            return;

        if (gapAngle > 0f)
        {
            float yaw = Mathf.Atan2(dx, dz) * Mathf.Rad2Deg;
            if (Mathf.Abs(Mathf.DeltaAngle(gapDirection, yaw)) < gapAngle * 0.5f)
                return; // standing in the gap
        }

        hasHit = true;

        if (playerParry != null && playerParry.IsParrying)
        {
            playerParry.CheckSuccessfulParry(playerPos);
            return;
        }

        playerHealth.TakeDamage(damage);
    }

    private void OnDestroy()
    {
        if (mesh != null)
            Destroy(mesh);
        if (material != null)
            Destroy(material);
    }
}

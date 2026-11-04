using System.Collections.Generic;
using UnityEngine;

// Procedural orbiting crystal shards + ground rune circle for the boss.
// Added at runtime: AddComponent<BossOrbitShards>().Setup(transform, height).
// The visuals live on a separate unparented root so they don't inherit the boss's spin.
public class BossOrbitShards : MonoBehaviour
{
    private const float ShardLength = 0.55f;
    private const float ShardWidth = 0.12f;
    private const float AssembleDuration = 0.45f;
    private const float RetireDuration = 0.3f;
    private const float PulseDuration = 0.35f;
    private const float BurstDuration = 1.3f;
    private const float StepFps = 12f;
    private const float TransitionDuration = 0.7f;

    private const float RingRadius = 3.2f;
    private const float RingBand = 0.12f;
    private const float InnerRingRadius = 2.75f;
    private const float InnerRingBand = 0.05f;
    private const int RingSegments = 48;
    private const int TickCount = 24;
    private const float TickLength = 0.32f;
    private const float TickWidth = 0.06f;
    private const float GroundOffset = 0.03f;

    private static readonly Color Phase1Color = new Color(1f, 0.6f, 0.2f, 1f);
    private static readonly Color Phase2Color = new Color(1f, 0.4f, 0.1f, 1f);
    private static readonly Color Phase3Color = new Color(1f, 0.2f, 0.15f, 1f);
    private static readonly Color HotWhite = new Color(1f, 0.92f, 0.85f, 1f);

    private class Shard
    {
        public Transform transform;
        public Material material;
        public float spawnTime;
        public float retireTime = -1f;
        public float seed;
        public Vector3 velocity;
        public Vector3 spin;
        public Vector3 lastTarget;
        public Quaternion lastRotation = Quaternion.identity;
    }

    private Transform center;
    private float height = 2f;
    private float groundY;
    private int phase;

    private GameObject root;
    private Transform ringTransform;
    private Material ringMaterial;
    private Mesh shardMesh;
    private Mesh ringMesh;
    private Light glowLight;
    private readonly List<Shard> shards = new List<Shard>();
    private readonly List<Shard> retiring = new List<Shard>();

    private float orbitTime;
    private float ringAngle;
    private float pulseTimer;
    private float transitionTimer;
    private float burstTimer = -1f;
    private float lastStepTime = -1f;
    private int stepIndex;

    public int ShardCount => shards.Count;

    public void Setup(Transform followCenter, float orbitHeight)
    {
        center = followCenter;
        height = orbitHeight;

        if (root == null)
            Build();

        groundY = FindGroundY();
        if (phase == 0)
            SetPhase(1);
        else
            UpdateVisuals(0f);
    }

    public void SetPhase(int newPhase)
    {
        newPhase = Mathf.Clamp(newPhase, 1, 3);
        if (newPhase == phase || burstTimer >= 0f)
            return;

        if (root == null)
            Build();

        phase = newPhase;
        transitionTimer = TransitionDuration;

        int target = CountForPhase(phase);
        while (shards.Count < target)
            shards.Add(CreateShard(shards.Count));

        while (shards.Count > target)
        {
            Shard extra = shards[shards.Count - 1];
            shards.RemoveAt(shards.Count - 1);
            extra.retireTime = Time.time;
            retiring.Add(extra);
        }

        if (glowLight != null)
        {
            glowLight.color = PhaseColor(phase);
            glowLight.range = 5f + phase * 1.5f;
        }

        Pulse();
    }

    public Vector3 GetShardPosition(int index)
    {
        if (index < 0 || index >= shards.Count || shards[index].transform == null)
            return center != null ? center.position : transform.position;

        return shards[index].transform.position;
    }

    public void Pulse()
    {
        pulseTimer = PulseDuration;
    }

    public void Burst()
    {
        if (burstTimer >= 0f || root == null)
            return;

        burstTimer = 0f;
        Vector3 origin = OrbitCenter();
        for (int i = 0; i < shards.Count; i++)
        {
            Shard shard = shards[i];
            Vector3 outward = shard.transform.position - origin;
            outward.y = 0f;
            if (outward.sqrMagnitude < 0.001f)
                outward = Random.insideUnitSphere;
            outward = outward.normalized;
            shard.velocity = outward * Random.Range(9f, 14f) + Vector3.up * Random.Range(2f, 6f);
            shard.spin = Random.onUnitSphere * Random.Range(540f, 1080f);
        }
    }

    private void Update()
    {
        if (root == null)
            return;

        if (center == null)
        {
            if (burstTimer < 0f)
            {
                Destroy(root);
                root = null;
                return;
            }
        }

        UpdateVisuals(Time.deltaTime);
    }

    private void OnDestroy()
    {
        // If the boss object dies mid-burst, let the flung shards linger briefly instead of popping.
        if (burstTimer >= 0f && root != null)
        {
            float remaining = Mathf.Max(0.05f, BurstDuration - burstTimer) * 0.5f;
            Destroy(root, remaining);
            for (int i = 0; i < shards.Count; i++)
                if (shards[i].material != null)
                    Destroy(shards[i].material, remaining);
            if (ringMaterial != null)
                Destroy(ringMaterial, remaining);
            if (shardMesh != null)
                Destroy(shardMesh, remaining);
            if (ringMesh != null)
                Destroy(ringMesh, remaining);
            for (int i = 0; i < retiring.Count; i++)
                DestroyMaterial(retiring[i].material);
            shards.Clear();
            retiring.Clear();
            root = null;
            return;
        }

        if (root != null)
            Destroy(root);

        for (int i = 0; i < shards.Count; i++)
            DestroyMaterial(shards[i].material);
        for (int i = 0; i < retiring.Count; i++)
            DestroyMaterial(retiring[i].material);
        shards.Clear();
        retiring.Clear();

        DestroyMaterial(ringMaterial);
        if (shardMesh != null)
            Destroy(shardMesh);
        if (ringMesh != null)
            Destroy(ringMesh);
    }

    private void UpdateVisuals(float deltaTime)
    {
        Vector3 origin = OrbitCenter();
        root.transform.position = Vector3.zero;

        pulseTimer = Mathf.Max(0f, pulseTimer - deltaTime);
        transitionTimer = Mathf.Max(0f, transitionTimer - deltaTime);
        float pulse = pulseTimer / PulseDuration;
        pulse *= pulse;

        if (burstTimer >= 0f)
        {
            UpdateBurst(deltaTime, origin);
            return;
        }

        orbitTime += deltaTime;

        // Phase 3 snaps to 12 fps steps for a crunchy PS1 jitter.
        bool stepped = phase >= 3;
        bool stepNow = true;
        float layoutTime = orbitTime;
        if (stepped)
        {
            float step = Mathf.Floor(orbitTime * StepFps) / StepFps;
            stepNow = step != lastStepTime;
            if (stepNow)
            {
                lastStepTime = step;
                stepIndex++;
            }
            layoutTime = step;
        }

        float flicker = phase >= 3 ? ((Hash(stepIndex, 7) % 4 == 0) ? 0.45f : 1f) : 1f;
        Color baseColor = PhaseColor(phase);
        float now = Time.time;

        for (int i = 0; i < shards.Count; i++)
        {
            Shard shard = shards[i];
            if (stepNow)
            {
                shard.lastTarget = LayoutPosition(i, layoutTime, origin, shard.seed);
                shard.lastRotation = LayoutRotation(i, layoutTime, origin, shard.lastTarget, shard.seed);
            }

            Vector3 target = shard.lastTarget;
            if (transitionTimer > 0f)
            {
                float blend = 1f - Mathf.Exp(-10f * deltaTime);
                shard.transform.position = Vector3.Lerp(shard.transform.position, target, blend);
            }
            else
            {
                shard.transform.position = target;
            }
            shard.transform.rotation = shard.lastRotation;

            float age = now - shard.spawnTime;
            float assemble = Mathf.Clamp01(age / AssembleDuration);
            float scale = AssembleCurve(assemble) * (1f + 0.35f * pulse);
            if (phase >= 3)
                scale *= 1f + 0.15f * ((Hash(stepIndex, i) % 3) - 1) * 0.5f;
            shard.transform.localScale = Vector3.one * scale;

            float white = Mathf.Max(1f - assemble, pulse * 0.8f);
            Color c = Color.Lerp(baseColor, HotWhite, white);
            float shardFlicker = phase >= 3 && Hash(stepIndex, i + 50) % 6 == 0 ? 0.5f : flicker;
            c = new Color(c.r * shardFlicker, c.g * shardFlicker, c.b * shardFlicker, 1f);
            shard.material.color = c;
        }

        UpdateRetiring(now);
        UpdateRing(deltaTime, origin, pulse, flicker, baseColor, 1f);
        UpdateLight(origin, pulse, flicker, 1f);
    }

    private void UpdateRetiring(float now)
    {
        for (int i = retiring.Count - 1; i >= 0; i--)
        {
            Shard shard = retiring[i];
            float t = (now - shard.retireTime) / RetireDuration;
            if (t >= 1f || shard.transform == null)
            {
                if (shard.transform != null)
                    Destroy(shard.transform.gameObject);
                DestroyMaterial(shard.material);
                retiring.RemoveAt(i);
                continue;
            }

            shard.transform.localScale = Vector3.one * (1f - t);
            shard.material.color = Color.Lerp(HotWhite, Color.clear, t);
        }
    }

    private void UpdateBurst(float deltaTime, Vector3 origin)
    {
        burstTimer += deltaTime;
        float t = Mathf.Clamp01(burstTimer / BurstDuration);
        float fade = 1f - t;
        Color baseColor = PhaseColor(phase);

        for (int i = 0; i < shards.Count; i++)
        {
            Shard shard = shards[i];
            shard.velocity *= Mathf.Exp(-1.8f * deltaTime);
            shard.velocity += Vector3.down * 6f * deltaTime;
            shard.transform.position += shard.velocity * deltaTime;
            shard.transform.rotation = Quaternion.Euler(shard.spin * deltaTime) * shard.transform.rotation;
            shard.transform.localScale = Vector3.one * Mathf.Lerp(1.3f, 0.2f, t);

            Color c = Color.Lerp(HotWhite, baseColor, Mathf.Clamp01(t * 3f));
            c.a = Mathf.Round(fade * 6f) / 6f;
            shard.material.color = c;
        }

        UpdateRetiring(Time.time);

        // Ring flashes, expands and dies.
        float ringScale = 1f + EaseOut(t) * 0.6f;
        if (ringTransform != null)
            ringTransform.localScale = new Vector3(ringScale, 1f, ringScale);
        UpdateRing(deltaTime, origin, 1f - t, 1f, baseColor, fade);
        UpdateLight(origin, 1f - t, 1f, fade);

        if (t >= 1f)
        {
            Destroy(root);
            root = null;
            for (int i = 0; i < shards.Count; i++)
                DestroyMaterial(shards[i].material);
            shards.Clear();
            enabled = false;
        }
    }

    private void UpdateRing(float deltaTime, Vector3 origin, float pulse, float flicker, Color baseColor, float alpha)
    {
        if (ringTransform == null)
            return;

        float speed = phase == 1 ? 12f : phase == 2 ? -28f : 90f;
        ringAngle += speed * deltaTime;

        float shownAngle = ringAngle;
        if (phase >= 3)
            shownAngle = Mathf.Floor(orbitTime * StepFps) / StepFps * speed;

        ringTransform.position = new Vector3(origin.x, groundY + GroundOffset, origin.z);
        ringTransform.rotation = Quaternion.Euler(0f, shownAngle, 0f);

        float strength = phase == 1 ? 0.45f : phase == 2 ? 0.7f : 0.95f;
        float breathe = 0.85f + 0.15f * Mathf.Sin(orbitTime * (1.5f + phase));
        float k = Mathf.Clamp01(strength * breathe * flicker + pulse * 0.5f);
        Color c = Color.Lerp(baseColor, HotWhite, pulse * 0.5f);
        ringMaterial.color = new Color(c.r, c.g, c.b, k * alpha);
    }

    private void UpdateLight(Vector3 origin, float pulse, float flicker, float fade)
    {
        if (glowLight == null)
            return;

        glowLight.transform.position = origin;
        float baseIntensity = phase == 1 ? 1.2f : phase == 2 ? 2f : 3f;
        glowLight.intensity = (baseIntensity * flicker + pulse * 2.5f) * fade;
        glowLight.color = Color.Lerp(PhaseColor(phase), HotWhite, pulse * 0.4f);
    }

    private Vector3 LayoutPosition(int index, float t, Vector3 origin, float seed)
    {
        float angle;
        float radius;
        float y = 0f;

        switch (phase)
        {
            case 1:
            {
                angle = index * (360f / 3f) + t * 28f;
                radius = 2.6f;
                y = Mathf.Sin(t * 1.4f + index * 2.1f) * 0.08f;
                break;
            }
            case 2:
            {
                int ring = index % 2;
                int slot = index / 2;
                float dir = ring == 0 ? 1f : -1f;
                angle = slot * 120f + ring * 60f + dir * t * (ring == 0 ? 62f : 48f);
                radius = ring == 0 ? 2.3f : 3.0f;
                y = (ring == 0 ? 0.35f : -0.25f) + Mathf.Sin(t * 2.6f + index * 1.3f) * 0.18f;
                break;
            }
            default:
            {
                float dir = index % 3 == 0 ? -1f : 1f;
                float speed = 110f + seed * 70f;
                angle = index * 36f + dir * t * speed + Mathf.Sin(t * 3.1f + seed * 9f) * 25f;
                radius = 2.4f + seed * 0.9f + Mathf.Sin(t * 4.3f + index) * 0.35f;
                y = Mathf.Sin(t * 5.2f + seed * 13f) * 0.45f;

                // Stepped random jitter, one new offset per 12fps step.
                int h = Hash(stepIndex, index);
                float jx = ((h & 0xff) / 255f - 0.5f) * 0.22f;
                float jy = (((h >> 8) & 0xff) / 255f - 0.5f) * 0.22f;
                radius += jx;
                y += jy;
                break;
            }
        }

        float rad = angle * Mathf.Deg2Rad;
        return origin + new Vector3(Mathf.Cos(rad) * radius, y, Mathf.Sin(rad) * radius);
    }

    private Quaternion LayoutRotation(int index, float t, Vector3 origin, Vector3 position, float seed)
    {
        Vector3 outward = position - origin;
        outward.y = 0f;
        if (outward.sqrMagnitude < 0.0001f)
            outward = Vector3.forward;
        outward.Normalize();
        Vector3 tangent = Vector3.Cross(Vector3.up, outward);

        switch (phase)
        {
            case 1:
                // Upright, slowly spinning about its long axis.
                return Quaternion.AngleAxis(t * 60f + index * 40f, Vector3.up);
            case 2:
            {
                // Leaning into the orbit direction.
                float lean = index % 2 == 0 ? 25f : -25f;
                return Quaternion.AngleAxis(lean, tangent) * Quaternion.AngleAxis(t * 120f + index * 30f, Vector3.up);
            }
            default:
            {
                // Tumbling, pointing roughly outward with erratic tilt.
                float tilt = 50f + Mathf.Sin(t * 6f + seed * 20f) * 35f;
                float roll = t * (300f + seed * 240f);
                return Quaternion.AngleAxis(tilt, tangent) * Quaternion.AngleAxis(roll, Vector3.up);
            }
        }
    }

    private Vector3 OrbitCenter()
    {
        Transform follow = center != null ? center : transform;
        Vector3 p = follow.position;
        return new Vector3(p.x, height, p.z);
    }

    private float FindGroundY()
    {
        Transform follow = center != null ? center : transform;
        Vector3 start = follow.position + Vector3.up * 0.5f;
        RaycastHit[] hits = Physics.RaycastAll(start, Vector3.down, 50f, ~0, QueryTriggerInteraction.Ignore);
        float best = float.NegativeInfinity;
        for (int i = 0; i < hits.Length; i++)
        {
            if (hits[i].transform.IsChildOf(follow))
                continue;
            if (hits[i].point.y > best && hits[i].point.y < follow.position.y)
                best = hits[i].point.y;
        }

        return float.IsNegativeInfinity(best) ? 0f : best;
    }

    private void Build()
    {
        root = new GameObject("Boss Orbit Shards FX");
        shardMesh = BuildShardMesh();
        ringMesh = BuildRingMesh();

        GameObject ringObject = new GameObject("Rune Circle", typeof(MeshFilter), typeof(MeshRenderer));
        ringObject.transform.SetParent(root.transform, false);
        ringObject.GetComponent<MeshFilter>().sharedMesh = ringMesh;
        MeshRenderer ringRenderer = ringObject.GetComponent<MeshRenderer>();
        ringMaterial = CreateMaterial(Phase1Color);
        ringRenderer.sharedMaterial = ringMaterial;
        ringRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        ringRenderer.receiveShadows = false;
        ringTransform = ringObject.transform;

        GameObject lightObject = new GameObject("Shard Glow");
        lightObject.transform.SetParent(root.transform, false);
        glowLight = lightObject.AddComponent<Light>();
        glowLight.type = LightType.Point;
        glowLight.color = Phase1Color;
        glowLight.range = 6.5f;
        glowLight.intensity = 1.2f;
        glowLight.shadows = LightShadows.None;
        glowLight.renderMode = LightRenderMode.ForcePixel;
    }

    private Shard CreateShard(int index)
    {
        GameObject shardObject = new GameObject("Shard " + index, typeof(MeshFilter), typeof(MeshRenderer));
        shardObject.transform.SetParent(root.transform, false);
        shardObject.GetComponent<MeshFilter>().sharedMesh = shardMesh;

        MeshRenderer renderer = shardObject.GetComponent<MeshRenderer>();
        Material material = CreateMaterial(HotWhite);
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;

        Shard shard = new Shard
        {
            transform = shardObject.transform,
            material = material,
            spawnTime = Time.time,
            seed = Hash(index, 1234) / (float)int.MaxValue,
        };

        // Assemble at the boss core and fly out to its slot.
        Vector3 origin = OrbitCenter();
        shard.transform.position = origin;
        shard.transform.localScale = Vector3.zero;
        shard.lastTarget = origin;
        return shard;
    }

    private static Material CreateMaterial(Color color)
    {
        Shader shader = Shader.Find("Sprites/Default");
        if (shader == null)
            shader = Shader.Find("Unlit/Color");

        Material material = new Material(shader);
        material.color = color;
        material.renderQueue = 3000;
        return material;
    }

    private static void DestroyMaterial(Material material)
    {
        if (material != null)
            Destroy(material);
    }

    // Elongated octahedron with per-face baked brightness (vertex colours) for a flat-shaded look.
    private static Mesh BuildShardMesh()
    {
        float half = ShardLength * 0.5f;
        Vector3 top = new Vector3(0f, half, 0f);
        Vector3 bottom = new Vector3(0f, -half * 0.8f, 0f);
        Vector3[] eq =
        {
            new Vector3(ShardWidth, 0.04f, 0f),
            new Vector3(0f, 0.04f, ShardWidth * 0.7f),
            new Vector3(-ShardWidth, 0.04f, 0f),
            new Vector3(0f, 0.04f, -ShardWidth * 0.7f),
        };

        List<Vector3> vertices = new List<Vector3>(24);
        List<Color> colors = new List<Color>(24);
        List<int> triangles = new List<int>(24);
        Vector3 lightDir = new Vector3(0.4f, 0.8f, -0.45f).normalized;

        for (int i = 0; i < 4; i++)
        {
            Vector3 a = eq[i];
            Vector3 b = eq[(i + 1) % 4];
            AddFace(vertices, colors, triangles, top, b, a, lightDir);
            AddFace(vertices, colors, triangles, bottom, a, b, lightDir);
        }

        Mesh mesh = new Mesh { name = "Boss Shard" };
        mesh.SetVertices(vertices);
        mesh.SetColors(colors);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    private static void AddFace(List<Vector3> vertices, List<Color> colors, List<int> triangles, Vector3 a, Vector3 b, Vector3 c, Vector3 lightDir)
    {
        Vector3 normal = Vector3.Cross(b - a, c - a).normalized;
        float shade = 0.45f + 0.55f * Mathf.Max(0f, Vector3.Dot(normal, lightDir));
        shade = Mathf.Round(shade * 5f) / 5f;
        Color color = new Color(shade, shade, shade, 1f);

        int start = vertices.Count;
        vertices.Add(a);
        vertices.Add(b);
        vertices.Add(c);
        colors.Add(color);
        colors.Add(color);
        colors.Add(color);
        triangles.Add(start);
        triangles.Add(start + 1);
        triangles.Add(start + 2);
    }

    // Flat outer band + thin inner band + radial tick marks, all in one mesh on the XZ plane.
    private static Mesh BuildRingMesh()
    {
        List<Vector3> vertices = new List<Vector3>();
        List<Color> colors = new List<Color>();
        List<int> triangles = new List<int>();

        AddBand(vertices, colors, triangles, RingRadius - RingBand * 0.5f, RingRadius + RingBand * 0.5f, 1f);
        AddBand(vertices, colors, triangles, InnerRingRadius - InnerRingBand * 0.5f, InnerRingRadius + InnerRingBand * 0.5f, 0.7f);

        for (int i = 0; i < TickCount; i++)
        {
            float angle = i * Mathf.PI * 2f / TickCount;
            bool major = i % 4 == 0;
            float length = major ? TickLength * 1.6f : TickLength;
            float width = major ? TickWidth * 1.5f : TickWidth;
            float outer = RingRadius - RingBand * 0.5f - 0.04f;
            float inner = outer - length;
            Vector3 dir = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
            Vector3 side = new Vector3(-dir.z, 0f, dir.x) * (width * 0.5f);

            int start = vertices.Count;
            vertices.Add(dir * inner - side);
            vertices.Add(dir * inner + side);
            vertices.Add(dir * outer + side);
            vertices.Add(dir * outer - side);
            Color c = new Color(1f, 1f, 1f, major ? 1f : 0.7f);
            colors.Add(c);
            colors.Add(c);
            colors.Add(c);
            colors.Add(c);
            AddQuad(triangles, start);
        }

        // Diamond glyphs between the two bands at the major ticks.
        for (int i = 0; i < 4; i++)
        {
            float angle = (i + 0.5f) * Mathf.PI * 0.5f;
            Vector3 dir = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
            Vector3 side = new Vector3(-dir.z, 0f, dir.x);
            Vector3 mid = dir * ((RingRadius + InnerRingRadius) * 0.5f);
            float s = 0.16f;

            int start = vertices.Count;
            vertices.Add(mid - dir * s);
            vertices.Add(mid + side * s * 0.6f);
            vertices.Add(mid + dir * s);
            vertices.Add(mid - side * s * 0.6f);
            for (int k = 0; k < 4; k++)
                colors.Add(Color.white);
            AddQuad(triangles, start);
        }

        Mesh mesh = new Mesh { name = "Boss Rune Circle" };
        mesh.SetVertices(vertices);
        mesh.SetColors(colors);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    private static void AddBand(List<Vector3> vertices, List<Color> colors, List<int> triangles, float inner, float outer, float alpha)
    {
        int start = vertices.Count;
        Color c = new Color(1f, 1f, 1f, alpha);
        for (int i = 0; i <= RingSegments; i++)
        {
            float angle = i * Mathf.PI * 2f / RingSegments;
            Vector3 dir = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
            vertices.Add(dir * inner);
            vertices.Add(dir * outer);
            colors.Add(c);
            colors.Add(c);
        }

        for (int i = 0; i < RingSegments; i++)
        {
            int a = start + i * 2;
            // Wind so the face points up (+Y).
            triangles.Add(a);
            triangles.Add(a + 3);
            triangles.Add(a + 1);
            triangles.Add(a);
            triangles.Add(a + 2);
            triangles.Add(a + 3);
        }
    }

    private static void AddQuad(List<int> triangles, int start)
    {
        // Clockwise when viewed from above so the face points up (+Y).
        triangles.Add(start);
        triangles.Add(start + 1);
        triangles.Add(start + 2);
        triangles.Add(start);
        triangles.Add(start + 2);
        triangles.Add(start + 3);
    }

    private static int CountForPhase(int value)
    {
        return value == 1 ? 3 : value == 2 ? 6 : 10;
    }

    private static Color PhaseColor(int value)
    {
        return value <= 1 ? Phase1Color : value == 2 ? Phase2Color : Phase3Color;
    }

    private static float AssembleCurve(float t)
    {
        if (t >= 1f)
            return 1f;
        // Overshoot to ~1.3 then settle, quantised into steps.
        float s = Mathf.Sin(t * Mathf.PI * 0.5f) * (1f + 0.3f * Mathf.Sin(t * Mathf.PI));
        return Mathf.Round(s * 8f) / 8f;
    }

    private static float EaseOut(float t)
    {
        float inv = 1f - t;
        return 1f - inv * inv * inv;
    }

    private static int Hash(int a, int b)
    {
        unchecked
        {
            int h = a * 73856093 ^ b * 19349663;
            h ^= h >> 13;
            h *= 1274126177;
            return h & 0x7fffffff;
        }
    }
}

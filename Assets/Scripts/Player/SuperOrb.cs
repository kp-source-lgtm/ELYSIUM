using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// The player's super attack: a faceted core that assembles in front of the player, rolls forward
// destroying every enemy in its path, and bursts apart when it hits a wall or reaches max range.
// The look comes from the RollingCore shader; this script builds the mesh and drives the shader values.
public class SuperOrb : MonoBehaviour
{
    [Header("Shape")]
    [SerializeField] private float radius = 1.6f;
    [SerializeField] private int subdivisions = 1;

    [Header("Timing")]
    [SerializeField] private float assembleDuration = 0.3f;
    [SerializeField] private float rollSpeed = 14f;
    [SerializeField] private float maxDistance = 11f;
    [SerializeField] private float burstDuration = 0.55f;

    [Header("Burst")]
    [Tooltip("How much the whole ball swells while it explodes (1 = no swell).")]
    [SerializeField] private float burstSwell = 1.8f;
    [Tooltip("How far the plates fly out, written to the shader's _BurstDistance.")]
    [SerializeField] private float burstSpread = 2.2f;
    [SerializeField] private float playerLockAfterLaunch = 0.15f;

    [Header("Damage")]
    [SerializeField] private int damage = 200;
    [SerializeField] private float killForce = 18f;
    [SerializeField] private float hitPadding = 0.3f;
    [SerializeField] private float burstRadiusMultiplier = 3f;

    [Header("Camera")]
    [SerializeField] private float launchShakeDuration = 0.2f;
    [SerializeField] private float launchShakeStrength = 0.4f;
    [SerializeField] private float killShakeDuration = 0.08f;
    [SerializeField] private float killShakeStrength = 0.25f;
    [SerializeField] private float burstShakeDuration = 0.4f;
    [SerializeField] private float burstShakeStrength = 0.85f;

    private static readonly int BurstId = Shader.PropertyToID("_Burst");
    private static readonly int FadeId = Shader.PropertyToID("_Fade");
    private static readonly int HitFlashId = Shader.PropertyToID("_HitFlash");
    private static readonly int BurstDistanceId = Shader.PropertyToID("_BurstDistance");

    private Supercharge source;
    private Health ignoredHealth;
    private GameObject burnEffectPrefab;
    private FixedCameraFollow cameraFollow;
    private Material material;
    private Vector3 direction = Vector3.forward;
    private float hitFlash;

    private readonly HashSet<Health> damagedTargets = new HashSet<Health>();

    private int damageLayers;
    private int blockLayers;
    private int groundLayers;

    // how long the player is held in place: the assemble animation plus a short beat after launch
    public float LockDuration => assembleDuration + playerLockAfterLaunch;

    public void Initialize(
        Supercharge source,
        Health ignoredHealth,
        AudioClip sound,
        float soundBlastTime,
        float soundVolume,
        GameObject burnEffectPrefab)
    {
        this.source = source;
        this.ignoredHealth = ignoredHealth;
        this.burnEffectPrefab = burnEffectPrefab;
        cameraFollow = FindFirstObjectByType<FixedCameraFollow>();

        damageLayers = LayerMask.GetMask("Default", "Enemy", "Environment");
        blockLayers = LayerMask.GetMask("Environment");
        groundLayers = LayerMask.GetMask("Default", "Environment");

        BuildVisual();
        PlaySound(sound, soundBlastTime, soundVolume);
        StartCoroutine(Run());
    }

    private IEnumerator Run()
    {
        // ---- assemble: plates fly in from outside and lock together in front of the player ----
        float elapsed = 0f;
        while (elapsed < assembleDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / assembleDuration);

            PlaceAtMuzzle();
            transform.localScale = Vector3.one * (radius * 2f * Mathf.Lerp(0.4f, 1f, t));
            material.SetFloat(BurstId, 1f - EaseOutCubic(t));

            yield return null;
        }

        material.SetFloat(BurstId, 0f);
        transform.localScale = Vector3.one * radius * 2f;

        if (source != null)
            source.OnLaserFired(direction);

        Shake(launchShakeDuration, launchShakeStrength);

        // ---- roll: move forward, spin to match distance travelled, destroy anything touched ----
        Vector3 rollAxis = Vector3.Cross(Vector3.up, direction).normalized;
        float travelled = 0f;
        bool hitWall = false;

        while (travelled < maxDistance && !hitWall)
        {
            float step = rollSpeed * Time.deltaTime;

            if (TryFindWall(step, out float wallDistance))
            {
                step = wallDistance;
                hitWall = true;
            }

            transform.position += direction * step;
            FollowGround();
            transform.Rotate(rollAxis, step / radius * Mathf.Rad2Deg, Space.World);
            travelled += step;

            DamageInRadius(radius + hitPadding);
            UpdateHitFlash();

            yield return null;
        }

        // ---- burst: plates blow outward and the core dithers away, with a final blast ----
        DamageInRadius(radius * burstRadiusMultiplier);
        Shake(burstShakeDuration, burstShakeStrength);

        // the plates assemble with a short spread, but blow out much further on the final burst
        material.SetFloat(BurstDistanceId, burstSpread);
        Vector3 restScale = transform.localScale;

        elapsed = 0f;
        while (elapsed < burstDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / burstDuration);
            float eased = EaseOutCubic(t);

            transform.localScale = restScale * Mathf.Lerp(1f, burstSwell, eased);
            material.SetFloat(BurstId, eased);
            material.SetFloat(FadeId, t * t);
            UpdateHitFlash();

            yield return null;
        }

        Destroy(gameObject);
    }

    private void PlaceAtMuzzle()
    {
        Vector3 origin;
        if (source != null)
            source.GetAim(out origin, out direction);
        else
            origin = transform.position;

        // sit the ball on the ground just ahead of the muzzle
        Vector3 position = origin + direction * radius;
        position.y = GroundHeight(position, origin.y) + radius;
        transform.position = position;
    }

    private void FollowGround()
    {
        Vector3 position = transform.position;
        position.y = GroundHeight(position, position.y - radius) + radius;
        transform.position = position;
    }

    private float GroundHeight(Vector3 around, float fallback)
    {
        Vector3 rayStart = around + Vector3.up * (radius + 1f);
        if (Physics.Raycast(rayStart, Vector3.down, out RaycastHit hit, radius + 4f, groundLayers, QueryTriggerInteraction.Ignore)
            && hit.collider.GetComponentInParent<Health>() == null)
            return hit.point.y;

        return fallback;
    }

    // looks ahead for a wall; floors and slopes (upward-facing hits) and enemies don't stop the ball
    private bool TryFindWall(float step, out float distance)
    {
        distance = step;
        Vector3 origin = transform.position + Vector3.up * 0.15f;

        RaycastHit[] hits = Physics.SphereCastAll(
            origin,
            radius * 0.7f,
            direction,
            step + radius * 0.3f,
            blockLayers,
            QueryTriggerInteraction.Ignore
        );

        bool found = false;
        float nearest = float.MaxValue;
        foreach (RaycastHit hit in hits)
        {
            if (hit.distance <= 0f || hit.normal.y > 0.5f)
                continue;
            if (hit.collider.GetComponentInParent<Health>() != null)
                continue;

            if (hit.distance < nearest)
            {
                nearest = hit.distance;
                found = true;
            }
        }

        if (found)
            distance = Mathf.Max(nearest - radius * 0.3f, 0f);

        return found;
    }

    private void DamageInRadius(float hitRadius)
    {
        Collider[] overlaps = Physics.OverlapSphere(
            transform.position,
            hitRadius,
            damageLayers,
            QueryTriggerInteraction.Ignore
        );

        foreach (Collider overlap in overlaps)
        {
            Health health = overlap.GetComponentInParent<Health>();
            if (health == null || health == ignoredHealth || health.IsDead)
                continue;
            if (!damagedTargets.Add(health))
                continue;

            // knock enemies forward and outward from the ball's path
            Vector3 away = health.transform.position - transform.position;
            away.y = 0f;
            Vector3 knock = (direction + away.normalized * 0.6f + Vector3.up * 0.4f).normalized * killForce;

            health.TakeDamage(damage, knock);

            if (health.IsDead)
            {
                SuperLaser.Blacken(health.gameObject);
                SuperLaser.Ignite(health.gameObject, burnEffectPrefab);
                hitFlash = 1f;
                Shake(killShakeDuration, killShakeStrength);
            }
        }
    }

    private void UpdateHitFlash()
    {
        hitFlash = Mathf.MoveTowards(hitFlash, 0f, Time.deltaTime * 6f);
        material.SetFloat(HitFlashId, hitFlash);
    }

    private void Shake(float duration, float strength)
    {
        if (cameraFollow != null)
            cameraFollow.Shake(duration, strength);
    }

    private void PlaySound(AudioClip clip, float blastTime, float volume)
    {
        if (clip == null)
            return;

        GameObject soundObject = new GameObject("SuperOrbSound");
        AudioSource audioSource = soundObject.AddComponent<AudioSource>();
        audioSource.clip = clip;
        audioSource.volume = volume;

        // line the clip's blast up with the moment the ball launches
        float startTime = Mathf.Clamp(blastTime - assembleDuration, 0f, Mathf.Max(clip.length - 0.05f, 0f));
        audioSource.time = startTime;
        audioSource.Play();
        Destroy(soundObject, clip.length - startTime);
    }

    private void BuildVisual()
    {
        MeshFilter meshFilter = gameObject.AddComponent<MeshFilter>();
        meshFilter.sharedMesh = BuildPlatedSphere(subdivisions);

        MeshRenderer meshRenderer = gameObject.AddComponent<MeshRenderer>();
        Material template = Resources.Load<Material>("RollingCore");
        material = template != null
            ? new Material(template)
            : new Material(Shader.Find("LateBloomers/RollingCore"));
        meshRenderer.sharedMaterial = material;

        material.SetFloat(BurstId, 1f);
        material.SetFloat(FadeId, 0f);
        material.SetFloat(HitFlashId, 0f);
    }

    private void OnDestroy()
    {
        if (material != null)
            Destroy(material);

        MeshFilter meshFilter = GetComponent<MeshFilter>();
        if (meshFilter != null && meshFilter.sharedMesh != null)
            Destroy(meshFilter.sharedMesh);
    }

    private static float EaseOutCubic(float t)
    {
        float inverse = 1f - t;
        return 1f - inverse * inverse * inverse;
    }

    // Low-poly sphere (subdivided icosahedron, radius 0.5) where every triangle is a separate plate:
    // vertices aren't shared, so each plate has a flat normal, its own barycentric corners (colour)
    // and its own centre (uv1). The RollingCore shader needs all three.
    private static Mesh BuildPlatedSphere(int subdivisions)
    {
        float t = (1f + Mathf.Sqrt(5f)) / 2f;
        Vector3[] corners =
        {
            new Vector3(-1, t, 0), new Vector3(1, t, 0), new Vector3(-1, -t, 0), new Vector3(1, -t, 0),
            new Vector3(0, -1, t), new Vector3(0, 1, t), new Vector3(0, -1, -t), new Vector3(0, 1, -t),
            new Vector3(t, 0, -1), new Vector3(t, 0, 1), new Vector3(-t, 0, -1), new Vector3(-t, 0, 1),
        };
        int[] faces =
        {
            0, 11, 5, 0, 5, 1, 0, 1, 7, 0, 7, 10, 0, 10, 11,
            1, 5, 9, 5, 11, 4, 11, 10, 2, 10, 7, 6, 7, 1, 8,
            3, 9, 4, 3, 4, 2, 3, 2, 6, 3, 6, 8, 3, 8, 9,
            4, 9, 5, 2, 4, 11, 6, 2, 10, 8, 6, 7, 9, 8, 1,
        };

        List<Vector3> triangles = new List<Vector3>();
        for (int i = 0; i < faces.Length; i++)
            triangles.Add(corners[faces[i]].normalized);

        for (int level = 0; level < subdivisions; level++)
        {
            List<Vector3> next = new List<Vector3>(triangles.Count * 4);
            for (int i = 0; i < triangles.Count; i += 3)
            {
                Vector3 a = triangles[i];
                Vector3 b = triangles[i + 1];
                Vector3 c = triangles[i + 2];
                Vector3 ab = ((a + b) * 0.5f).normalized;
                Vector3 bc = ((b + c) * 0.5f).normalized;
                Vector3 ca = ((c + a) * 0.5f).normalized;

                next.AddRange(new[] { a, ab, ca, b, bc, ab, c, ca, bc, ab, bc, ca });
            }
            triangles = next;
        }

        int count = triangles.Count;
        Vector3[] vertices = new Vector3[count];
        Vector3[] normals = new Vector3[count];
        Color[] colors = new Color[count];
        List<Vector3> centroids = new List<Vector3>(count);
        int[] indices = new int[count];

        Color[] barycentric = { new Color(1, 0, 0, 1), new Color(0, 1, 0, 1), new Color(0, 0, 1, 1) };

        for (int i = 0; i < count; i += 3)
        {
            Vector3 p0 = triangles[i] * 0.5f;
            Vector3 p1 = triangles[i + 1] * 0.5f;
            Vector3 p2 = triangles[i + 2] * 0.5f;
            Vector3 centre = (p0 + p1 + p2) / 3f;

            // Unity treats clockwise triangles as front-facing; flip any that face inward
            Vector3 normal = Vector3.Cross(p1 - p0, p2 - p0).normalized;
            if (Vector3.Dot(normal, centre) < 0f)
            {
                (p1, p2) = (p2, p1);
                normal = -normal;
            }

            Vector3[] plate = { p0, p1, p2 };
            for (int k = 0; k < 3; k++)
            {
                vertices[i + k] = plate[k];
                normals[i + k] = normal;
                colors[i + k] = barycentric[k];
                centroids.Add(centre);
                indices[i + k] = i + k;
            }
        }

        Mesh mesh = new Mesh { name = "RollingCorePlates" };
        mesh.vertices = vertices;
        mesh.normals = normals;
        mesh.colors = colors;
        mesh.SetUVs(1, centroids);
        mesh.triangles = indices;
        mesh.RecalculateBounds();
        // the plates fly outward on burst, so give the bounds room to avoid being culled early
        mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 12f);
        return mesh;
    }
}

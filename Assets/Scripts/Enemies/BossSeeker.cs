using System.Collections.Generic;
using UnityEngine;

// A homing octahedron orb. It winds up in place, then launches and steers toward the player
// on the XZ plane. Parrying it sends it back at the boss for heavy damage.
public class BossSeeker : MonoBehaviour
{
    private const float BodySize = 0.45f;
    private const float WindUpDuration = 0.35f;
    private const float AppearDuration = 0.1f;
    private const float RampDuration = 0.5f;
    private const float StartSpeedFactor = 0.4f;
    private const float ReflectSpeedFactor = 1.35f;
    private const float PlayerHitDistance = 0.7f;
    private const float OwnerHitDistance = 2f;
    private const int ReflectDamageMultiplier = 4;
    private const int WallMask = 256;
    private const float SpinSpeed = 600f;
    private const float StepFps = 12f;

    private const float LightRange = 3f;
    private const float LightIntensity = 2.5f;
    private const float PopDuration = 0.5f;
    private const float PopFlashDuration = 0.18f;
    private const float PopFlashIntensity = 5f;
    private const float PopRingDuration = 0.25f;

    private static readonly Color ShadowColor = new Color(1f, 0.35f, 0.08f, 0.35f);
    private static readonly Color ReflectedTint = new Color(1f, 1f, 0.85f);
    private static readonly Color ReflectedGlow = new Color(1f, 0.85f, 0.45f);
    private static readonly Color RingColor = new Color(1f, 0.62f, 0.22f, 0.9f);

    private readonly List<Object> ownedAssets = new List<Object>();

    private Vector3 direction;
    private float speed;
    private float turnRate;
    private float lifetime;
    private int damage;
    private Health owner;

    private PlayerController player;
    private Health playerHealth;
    private PlayerParry playerParry;

    private float age;
    private float flightTime;
    private bool launched;
    private bool reflected;
    private bool popped;
    private float popElapsed;

    private Transform body;
    private Transform shadow;
    private Transform popRing;
    private Mesh bodyMesh;
    private Material bodyMaterial;
    private Material shadowMaterial;
    private Material ringMaterial;
    private TrailRenderer trail;
    private Light glow;
    private Quaternion spinAxis;
    private BossAttackFx.DebrisBurst debris;
    private float groundY;

    public static BossSeeker Spawn(Vector3 position, Vector3 initialDirection, float speed, float turnRate, float lifetime, int damage, Health owner)
    {
        GameObject root = new GameObject("BossSeeker");
        root.transform.position = position;

        BossSeeker seeker = root.AddComponent<BossSeeker>();
        seeker.direction = FlatDirection(initialDirection, Vector3.forward);
        seeker.speed = Mathf.Max(speed, 0f);
        seeker.turnRate = Mathf.Max(turnRate, 0f);
        seeker.lifetime = Mathf.Max(lifetime, 0f);
        seeker.damage = damage;
        seeker.owner = owner;
        seeker.Build();
        return seeker;
    }

    private void Build()
    {
        player = FindAnyObjectByType<PlayerController>();
        if (player != null)
        {
            playerHealth = player.GetComponent<Health>();
            playerParry = player.GetComponent<PlayerParry>();
            if (playerParry == null)
                playerParry = player.GetComponentInChildren<PlayerParry>();
        }

        bodyMesh = Own(BossAttackFx.CreateOctahedronMesh(BodySize, 1.3f));
        bodyMaterial = Own(BossAttackFx.CreateSolidMaterial(Color.white));
        GameObject bodyObject = BossAttackFx.CreateMeshObject("Body", transform, bodyMesh, bodyMaterial);
        body = bodyObject.transform;
        body.localScale = Vector3.zero;
        spinAxis = Quaternion.Euler(Random.Range(-20f, 20f), Random.Range(0f, 360f), Random.Range(-20f, 20f));

        Material trailMaterial = Own(BossAttackFx.CreateMaterial(Color.white, 3005));
        trail = BossAttackFx.AddTrail(gameObject, trailMaterial, BossAttackFx.GlowColor, 0.32f, 0.25f);
        trail.emitting = false;

        glow = BossAttackFx.CreateLight(transform, Vector3.zero, BossAttackFx.GlowColor, LightRange, LightIntensity);

        Mesh ringMesh = Own(BossAttackFx.CreateRingMesh(32, 0.75f));
        ringMaterial = Own(BossAttackFx.CreateMaterial(RingColor, 3003));
        popRing = BossAttackFx.CreateMeshObject("PopRing", transform, ringMesh, ringMaterial).transform;
        popRing.gameObject.SetActive(false);

        BuildGroundShadow();
    }

    // A soft glow disc on the floor under the orb so its ground position reads from the isometric camera.
    private void BuildGroundShadow()
    {
        if (!Physics.Raycast(transform.position, Vector3.down, out RaycastHit hit, 20f, 257, QueryTriggerInteraction.Ignore))
            return;

        groundY = hit.point.y + 0.03f;
        Mesh discMesh = Own(BossAttackFx.CreateDiscMesh(24));
        shadowMaterial = Own(BossAttackFx.CreateMaterial(ShadowColor, 3000));
        shadow = BossAttackFx.CreateMeshObject("GroundGlow", transform, discMesh, shadowMaterial).transform;
        shadow.localScale = new Vector3(0.45f, 1f, 0.45f);
        PlaceShadow();
    }

    private void Update()
    {
        if (popped)
        {
            UpdatePop();
            return;
        }

        age += Time.deltaTime;
        Spin();

        if (age < WindUpDuration)
        {
            UpdateWindUp();
            return;
        }

        if (!launched)
            Launch();

        flightTime += Time.deltaTime;
        if (flightTime >= lifetime)
        {
            Pop();
            return;
        }

        if (!reflected)
            Steer();

        Move();
    }

    private void Spin()
    {
        float steppedAge = BossAttackFx.Stepped(age, StepFps);
        body.localRotation = spinAxis * Quaternion.Euler(steppedAge * SpinSpeed * 0.3f, steppedAge * SpinSpeed, 0f);
    }

    // Hover in place, grow in, and pulse in hard steps so the launch is telegraphed.
    private void UpdateWindUp()
    {
        float appear = Mathf.Clamp01(age / AppearDuration);
        bool pulseOn = Mathf.FloorToInt(age * 20f) % 2 == 0;
        float pulse = pulseOn ? 1.25f : 0.85f;

        body.localScale = Vector3.one * appear * pulse;
        glow.intensity = LightIntensity * appear * (pulseOn ? 1.6f : 0.6f);
        if (shadow != null)
            shadow.localScale = Vector3.one * Mathf.Lerp(0.2f, 0.45f, appear);
    }

    private void Launch()
    {
        launched = true;
        body.localScale = Vector3.one;
        glow.intensity = LightIntensity;
        trail.Clear();
        trail.emitting = true;
    }

    private void Steer()
    {
        if (player == null || !player.isActiveAndEnabled)
            return;

        Vector3 toPlayer = player.transform.position - transform.position;
        toPlayer.y = 0f;
        if (toPlayer.sqrMagnitude < 0.0001f)
            return;

        direction = Vector3.RotateTowards(direction, toPlayer.normalized, turnRate * Mathf.Deg2Rad * Time.deltaTime, 0f);
        direction.y = 0f;
        direction.Normalize();
    }

    private void Move()
    {
        float speedFactor = reflected
            ? ReflectSpeedFactor
            : Mathf.Lerp(StartSpeedFactor, 1f, Mathf.Clamp01(flightTime / RampDuration));
        float step = speed * speedFactor * Time.deltaTime;

        if (Physics.Raycast(transform.position, direction, out RaycastHit wallHit, step, WallMask, QueryTriggerInteraction.Ignore))
        {
            transform.position = wallHit.point - direction * 0.05f;
            Pop();
            return;
        }

        transform.position += direction * step;
        PlaceShadow();

        if (reflected)
            CheckOwnerHit();
        else
            CheckPlayerHit();
    }

    private void CheckPlayerHit()
    {
        if (player == null || !player.isActiveAndEnabled || playerHealth == null || playerHealth == owner)
            return;

        if (HorizontalDistance(player.transform.position) >= PlayerHitDistance)
            return;

        if (playerParry != null && playerParry.IsParrying)
        {
            playerParry.CheckSuccessfulParry(transform.position);
            Reflect();
            return;
        }

        playerHealth.TakeDamage(damage);
        Pop();
    }

    private void CheckOwnerHit()
    {
        if (owner == null || owner.IsDead)
            return;

        if (HorizontalDistance(owner.transform.position) >= OwnerHitDistance)
            return;

        owner.TakeDamage(damage * ReflectDamageMultiplier);
        Pop();
    }

    // Send the orb back the way it came (aimed at the boss when possible) and stop homing.
    private void Reflect()
    {
        reflected = true;
        flightTime = 0f;

        Vector3 reversed = -direction;
        if (owner != null && !owner.IsDead)
            direction = FlatDirection(owner.transform.position - transform.position, reversed);
        else
            direction = reversed;

        bodyMaterial.color = ReflectedTint;
        glow.color = ReflectedGlow;
        glow.intensity = LightIntensity * 1.5f;
        BossAttackFx.SetTrailColor(trail, ReflectedGlow);
        trail.widthMultiplier = 1.4f;
        body.localScale = Vector3.one * 1.2f;
    }

    private void Pop()
    {
        popped = true;
        trail.emitting = false;
        body.gameObject.SetActive(false);
        if (shadow != null)
            shadow.gameObject.SetActive(false);

        glow.intensity = PopFlashIntensity;
        glow.range = LightRange * 1.5f;
        popRing.gameObject.SetActive(true);

        float floor = shadow != null ? groundY : transform.position.y - 2f;
        debris = new BossAttackFx.DebrisBurst(transform, transform.position, Random.Range(5, 8),
            bodyMesh, bodyMaterial, 0.35f, 2f, 4.5f, 1f, 3f, PopDuration, floor);
    }

    private void UpdatePop()
    {
        popElapsed += Time.deltaTime;

        glow.intensity = PopFlashIntensity * (1f - Mathf.Clamp01(popElapsed / PopFlashDuration));

        float ring = Mathf.Clamp01(popElapsed / PopRingDuration);
        float ringRadius = Mathf.Lerp(0.2f, 1.1f, 1f - (1f - ring) * (1f - ring));
        popRing.localScale = new Vector3(ringRadius, 1f, ringRadius);
        Color ringColor = reflected ? new Color(ReflectedGlow.r, ReflectedGlow.g, ReflectedGlow.b, RingColor.a) : RingColor;
        ringColor.a *= 1f - ring;
        ringMaterial.color = ringColor;

        if (debris != null)
            debris.Update(Time.deltaTime);

        if (popElapsed >= PopDuration)
            Destroy(gameObject);
    }

    private void PlaceShadow()
    {
        if (shadow == null)
            return;

        shadow.position = new Vector3(transform.position.x, groundY, transform.position.z);
    }

    private float HorizontalDistance(Vector3 point)
    {
        Vector3 offset = point - transform.position;
        offset.y = 0f;
        return offset.magnitude;
    }

    private static Vector3 FlatDirection(Vector3 vector, Vector3 fallback)
    {
        vector.y = 0f;
        return vector.sqrMagnitude > 0.0001f ? vector.normalized : fallback;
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

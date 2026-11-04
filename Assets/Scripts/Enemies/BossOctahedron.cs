using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// "The Heart": a three phase boss.
//   Phase I   (100% - 66%)  AWAKENING  - sweeping plus laser, aimed lasers, bullet spiral.
//   Phase II  (66%  - 33%)  FRACTURE   - shockwave rings with gaps, meteor rain, homing seekers, laser fans.
//   Phase III (33%  - 0%)   OVERLOAD   - eight-beam sweep under meteor fire, nova bursts, seeker swarms.
// Crossing a threshold interrupts the current attack and plays a transition: the boss spins up,
// goes invulnerable, and a shockwave + bullet nova blasts out from the core.
public class BossOctahedron : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Health health;
    [SerializeField] private Collider hurtbox;
    [SerializeField] private Transform glareAnchor;
    [SerializeField] private BossGate exitGate;
    [SerializeField] private GameObject glarePrefab;
    [SerializeField] private float glareScale = 2.5f;

    [Header("Death Shards")]
    [SerializeField] private MeshFilter bodyMesh;
    [SerializeField] private Light bodyLight;
    private const float ShardSpeed = 9f;
    private const float ShardUpSpeed = 4f;
    private const float ShardSpin = 12f;
    private const float ShardLifetime = 4f;
    private const float ShardShrinkDuration = 1f;
    private const float ShardThickness = 0.08f;
    private const float MinOverlapLaserDelay = 1.5f;
    private const float MaxOverlapLaserDelay = 3f;

    [Header("Player Healing")]
    [SerializeField] private int healPerHit = 20;
    [SerializeField] private float musicFadeDuration = 4f;

    [Header("Sequence")]
    [SerializeField] private float startDelay = 3f;
    [SerializeField] private float pauseBetweenAttacks = 1.2f;
    [SerializeField] private int minLasersBetween = 1;
    [SerializeField] private int maxLasersBetween = 3;
    [SerializeField] private float attackHeight = 1f;

    [Header("Standard Laser")]
    [SerializeField] private EnemyLaser laserPrefab;
    [SerializeField] private float laserChargeDuration = 0.9f;
    [SerializeField] private float laserGap = 0.6f;
    [SerializeField] private float laserMuzzleDistance = 2f;

    [Header("Plus Laser")]
    [SerializeField] private Material plusBeamMaterial;
    [SerializeField] private float plusWarningDuration = 1.2f;
    [SerializeField] private float plusSweepDuration = 7f;
    [SerializeField] private float plusSweepAngle = 180f;
    [SerializeField] private float plusRange = 30f;
    [SerializeField] private float plusWidth = 0.9f;
    [SerializeField] private float plusWarningWidth = 0.15f;
    [SerializeField] private float plusHitRadius = 0.4f;
    [SerializeField] private int plusDamage = 15;
    [SerializeField] private float plusDamageInterval = 0.4f;
    [SerializeField] private LayerMask plusWallLayers = 257;
    [SerializeField] private LayerMask plusHitLayers = 64;

    [Header("Spiral")]
    [SerializeField] private EnemyProjectile bulletPrefab;
    [SerializeField] private int spiralArms = 3;
    [SerializeField] private float spiralDuration = 5f;
    [SerializeField] private float spiralFireInterval = 0.1f;
    [SerializeField] private float spiralTurnSpeed = 70f;

    [Header("Phases")]
    [SerializeField, Range(0f, 1f)] private float phaseTwoThreshold = 0.66f;
    [SerializeField, Range(0f, 1f)] private float phaseThreeThreshold = 0.33f;
    [SerializeField] private float phaseTwoPause = 0.9f;
    [SerializeField] private float phaseThreePause = 0.55f;
    [SerializeField] private Color phaseOneColor = new Color(1f, 0.5f, 0.12f, 1f);
    [SerializeField] private Color phaseTwoColor = new Color(1f, 0.3f, 0.06f, 1f);
    [SerializeField] private Color phaseThreeColor = new Color(1f, 0.1f, 0.12f, 1f);

    [Header("Shockwave")]
    [SerializeField] private float shockwaveRadius = 24f;
    [SerializeField] private float shockwaveSpeed = 9f;
    [SerializeField] private int shockwaveDamage = 25;
    [SerializeField] private float shockwaveGap = 55f;
    [SerializeField] private int transitionShockDamage = 15;

    [Header("Meteors")]
    [SerializeField] private float meteorRadius = 2.2f;
    [SerializeField] private float meteorFallDelay = 1.2f;
    [SerializeField] private int meteorDamage = 30;
    [SerializeField] private float meteorScatter = 6f;
    [SerializeField] private LayerMask groundLayers = 257;

    [Header("Seekers")]
    [SerializeField] private float seekerSpeed = 8.5f;
    [SerializeField] private float seekerTurnRate = 100f;
    [SerializeField] private float seekerLifetime = 6f;
    [SerializeField] private int seekerDamage = 15;

    [Header("Nova")]
    [SerializeField] private float novaChargeDuration = 1.6f;
    [SerializeField] private int novaBullets = 28;
    [SerializeField] private int novaWaves = 3;

    private EnemyAttackGlare glare;
    private readonly List<LineRenderer> plusBeams = new List<LineRenderer>();
    private readonly List<Material> plusMaterials = new List<Material>();
    private float nextPlusDamageTime;
    private int lastHealth = -1;

    private int phase = 1;
    private bool transitioning;
    private bool dead;
    private FixedCameraFollow cameraFollow;
    private BossOrbitShards orbit;

    // Body presentation (driven in Update so it survives StopAllCoroutines).
    private Transform bodyTransform;
    private Vector3 bodyBaseScale = Vector3.one;
    private MeshRenderer bodyRenderer;
    private MaterialPropertyBlock bodyBlock;
    private Color bodyBaseColor = Color.white;
    private float baseLightIntensity = 2.5f;
    private float baseLightRange = 8f;
    private float spinBoost;
    private float pump;
    private float flare;

    private Vector3 AttackOrigin => new Vector3(transform.position.x, attackHeight, transform.position.z);
    private float Pause => phase == 1 ? pauseBetweenAttacks : phase == 2 ? phaseTwoPause : phaseThreePause;
    private Color PhaseColor => phase == 1 ? phaseOneColor : phase == 2 ? phaseTwoColor : phaseThreeColor;

    // ------------------------------------------------------------------ lifecycle

    private void Awake()
    {
        if (health == null)
            health = GetComponentInChildren<Health>();

        if (glarePrefab != null)
        {
            Transform anchor = glareAnchor != null ? glareAnchor : transform;
            GameObject glareObject = Instantiate(glarePrefab, anchor.position, anchor.rotation, anchor);
            glare = glareObject.GetComponent<EnemyAttackGlare>();
            glareObject.transform.localScale = glareObject.transform.localScale * glareScale;
        }

        if (bodyMesh != null)
        {
            bodyTransform = bodyMesh.transform;
            bodyBaseScale = bodyTransform.localScale;
            bodyRenderer = bodyMesh.GetComponent<MeshRenderer>();
            bodyBlock = new MaterialPropertyBlock();

            if (bodyRenderer != null && bodyRenderer.sharedMaterial != null && bodyRenderer.sharedMaterial.HasProperty("_Color"))
                bodyBaseColor = bodyRenderer.sharedMaterial.GetColor("_Color");
        }

        if (bodyLight != null)
        {
            baseLightIntensity = bodyLight.intensity;
            baseLightRange = bodyLight.range;
        }
    }

    private void OnEnable()
    {
        if (health != null)
            health.HealthChanged += OnHealthChanged;
    }

    private void OnDisable()
    {
        if (health != null)
            health.HealthChanged -= OnHealthChanged;
    }

    private void Start()
    {
        if (health != null)
            lastHealth = health.CurrentHealth;

        cameraFollow = FindFirstObjectByType<FixedCameraFollow>();

        orbit = gameObject.AddComponent<BossOrbitShards>();
        orbit.Setup(health != null ? health.transform : transform, attackHeight + 0.6f);
        orbit.SetPhase(1);

        StartCoroutine(RunSequence());
    }

    private void Update()
    {
        if (dead)
            return;

        float dt = Time.deltaTime;
        spinBoost = Mathf.MoveTowards(spinBoost, 0f, 500f * dt);
        pump = Mathf.MoveTowards(pump, 0f, 0.8f * dt);
        flare = Mathf.MoveTowards(flare, 0f, 2.5f * dt);

        float phaseSpin = phase == 1 ? 0f : phase == 2 ? 40f : 110f;
        if (bodyTransform != null)
        {
            bodyTransform.Rotate(0f, (spinBoost + phaseSpin) * dt, 0f, Space.World);

            // Stepped heartbeat: quantised to 12 fps for the PS1 feel.
            float stepped = Mathf.Floor(Time.time * 12f) / 12f;
            float beatRate = phase == 1 ? 1.2f : phase == 2 ? 2f : 3.4f;
            float beat = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(stepped * beatRate * Mathf.PI * 2f)), 8f);
            float beatAmount = phase == 1 ? 0.03f : phase == 2 ? 0.06f : 0.1f;
            float jitter = phase == 3 ? Random.Range(-0.02f, 0.02f) : 0f;
            bodyTransform.localScale = bodyBaseScale * (1f + beat * beatAmount + pump + jitter);
        }

        if (bodyLight != null)
        {
            bodyLight.color = Color.Lerp(bodyLight.color, PhaseColor, 4f * dt);
            float phaseBoost = phase == 1 ? 1f : phase == 2 ? 1.35f : 1.8f;
            float flicker = phase == 3 ? Random.Range(0.85f, 1.15f) : 1f;
            bodyLight.intensity = baseLightIntensity * phaseBoost * flicker * (1f + flare * 1.5f + pump * 3f);
            bodyLight.range = baseLightRange * (phase == 3 ? 1.4f : phase == 2 ? 1.2f : 1f) * (1f + flare * 0.5f);
        }

        if (bodyRenderer != null && phase > 1)
        {
            float heat = phase == 2 ? 0.25f : 0.45f + 0.15f * Mathf.Sin(Time.time * 9f);
            heat = Mathf.Clamp01(heat + flare * 0.5f);
            bodyRenderer.GetPropertyBlock(bodyBlock);
            bodyBlock.SetColor("_Color", Color.Lerp(bodyBaseColor, PhaseColor, heat));
            bodyRenderer.SetPropertyBlock(bodyBlock);
        }
    }

    private PlayerController FindPlayer()
    {
        return FindAnyObjectByType<PlayerController>();
    }

    private IEnumerator Wait(float duration)
    {
        for (float elapsed = 0f; elapsed < duration; elapsed += Time.deltaTime)
            yield return null;
    }

    // ------------------------------------------------------------------ phase flow

    private IEnumerator RunSequence()
    {
        yield return Wait(startDelay);
        yield return RunPhase(phase);
    }

    private IEnumerator RunPhase(int current)
    {
        if (current == 1)
            yield return PhaseOne();
        else if (current == 2)
            yield return PhaseTwo();
        else
            yield return PhaseThree();
    }

    private IEnumerator PhaseOne()
    {
        while (true)
        {
            yield return WithRandomLasers(PlusLaser(4, plusSweepAngle, plusSweepDuration));
            yield return Wait(Pause);
            yield return StandardLasers();
            yield return Wait(Pause);
            yield return WithRandomLasers(Spiral(spiralArms, spiralDuration, spiralTurnSpeed, spiralFireInterval));
            yield return Wait(Pause);
            yield return StandardLasers();
            yield return Wait(Pause);
        }
    }

    private IEnumerator PhaseTwo()
    {
        while (true)
        {
            yield return ShockwaveVolley(3, shockwaveGap, 1.1f);
            yield return Wait(Pause);
            yield return WithRandomLasers(MeteorRain(8, 3.5f));
            yield return Wait(Pause);
            yield return WithRandomLasers(PlusLaser(4, 180f, 5f));
            yield return Wait(Pause);
            yield return SeekerVolley(4);
            yield return Wait(Pause);
            yield return LaserFan(3, 28f);
            yield return Wait(Pause * 0.5f);
            yield return WithRandomLasers(Spiral(4, 4.5f, -spiralTurnSpeed * 1.3f, 0.09f));
            yield return Wait(Pause);
        }
    }

    private IEnumerator PhaseThree()
    {
        while (true)
        {
            yield return Nova();
            yield return Wait(Pause);
            yield return Together(PlusLaser(8, 135f, 6f), MeteorRain(10, 5.5f));
            yield return Wait(Pause);
            yield return SeekerVolley(6);
            yield return Wait(Pause * 0.5f);
            yield return ShockwaveVolley(4, shockwaveGap * 0.75f, 0.85f);
            yield return Wait(Pause);
            yield return Together(Spiral(5, 5f, spiralTurnSpeed * 1.6f, 0.085f), RepeatedLaserFans(3, 5, 20f));
            yield return Wait(Pause);
        }
    }

    private void OnHealthChanged(int current, int maximum)
    {
        if (lastHealth >= 0 && current < lastHealth)
        {
            HealPlayer();
            flare = Mathf.Max(flare, 0.4f);
        }

        lastHealth = current;

        if (dead)
            return;

        if (current <= 0)
        {
            Die();
            return;
        }

        CheckPhase(current, maximum);
    }

    private void CheckPhase(int current, int maximum)
    {
        if (transitioning || maximum <= 0)
            return;

        float normalized = (float)current / maximum;
        int target = normalized <= phaseThreeThreshold ? 3 : normalized <= phaseTwoThreshold ? 2 : 1;

        if (target > phase)
            BeginTransition(phase + 1);
    }

    private void BeginTransition(int next)
    {
        StopAllCoroutines();
        CleanupAttacks();
        StartCoroutine(Transition(next));
    }

    private IEnumerator Transition(int next)
    {
        transitioning = true;
        if (health != null)
            health.Invincible = true;

        // 1. Shudder: the core spins up and flickers while the camera rumbles.
        if (cameraFollow != null)
        {
            cameraFollow.Shake(1f, 0.12f);
            cameraFollow.SetZoom(0.1f);
        }

        if (orbit != null)
            orbit.Pulse();

        for (float t = 0f; t < 1f; t += Time.deltaTime)
        {
            spinBoost = Mathf.Lerp(0f, 1100f, t);
            pump = 0.15f * t;
            flare = Random.value < 0.35f ? 1f : 0.2f;
            if (glare != null)
                glare.SetProgress(t);
            yield return null;
        }

        HideGlare();

        // 2. Crack: flash, shockwave, nova.
        phase = next;

        DamageFeedback.HitStop();
        DamageFeedback.FlashVignette(PhaseColor, 0.45f, 0.5f);

        if (cameraFollow != null)
        {
            cameraFollow.SetZoom(0f);
            cameraFollow.Shake(0.7f, 0.55f);
            cameraFollow.PunchZoom(-0.18f, 0.6f);
        }

        if (orbit != null)
        {
            orbit.SetPhase(next);
            orbit.Pulse();
        }

        pump = 0.35f;
        flare = 1f;

        BossShockwave.Spawn(GroundPoint(transform.position), shockwaveRadius, shockwaveSpeed * 1.5f, transitionShockDamage, 0f, 0f, health);
        FireRing(next == 2 ? 20 : 30, Random.Range(0f, 360f));

        yield return Wait(0.35f);
        FireRing(next == 2 ? 20 : 30, Random.Range(0f, 360f));

        yield return Wait(1.4f);

        if (health != null)
            health.Invincible = false;
        transitioning = false;

        // Big hits can skip straight past the next threshold.
        if (health != null)
        {
            CheckPhase(health.CurrentHealth, health.MaximumHealth);
            if (transitioning)
                yield break;
        }

        yield return RunPhase(phase);
    }

    private void CleanupAttacks()
    {
        DestroyPlusBeams();
        HideGlare();

        if (cameraFollow != null)
            cameraFollow.SetZoom(0f);
    }

    // Runs two attacks at the same time and waits for both.
    private IEnumerator Together(IEnumerator first, IEnumerator second)
    {
        bool firstDone = false;
        bool secondDone = false;
        StartCoroutine(Track(first, () => firstDone = true));
        StartCoroutine(Track(second, () => secondDone = true));

        while (!firstDone || !secondDone)
            yield return null;
    }

    private IEnumerator Track(IEnumerator routine, System.Action onDone)
    {
        yield return routine;
        onDone();
    }

    // ------------------------------------------------------------------ phase I attacks

    private IEnumerator WithRandomLasers(IEnumerator attack)
    {
        Coroutine lasers = StartCoroutine(RandomLasers());

        yield return attack;

        StopCoroutine(lasers);
        HideGlare();
    }

    private IEnumerator RandomLasers()
    {
        float speed = phase == 3 ? 0.6f : phase == 2 ? 0.8f : 1f;

        while (true)
        {
            yield return Wait(Random.Range(MinOverlapLaserDelay, MaxOverlapLaserDelay) * speed);
            yield return StandardLaser();
        }
    }

    private IEnumerator StandardLasers()
    {
        int count = Random.Range(minLasersBetween, maxLasersBetween + 1);

        for (int i = 0; i < count; i++)
        {
            yield return StandardLaser();

            if (i < count - 1)
                yield return Wait(laserGap);
        }
    }

    private IEnumerator StandardLaser()
    {
        yield return LaserFan(1, 0f);
    }

    // Charges once, then fires `count` lasers spread across `spread` degrees, centred on the player.
    private IEnumerator LaserFan(int count, float spread)
    {
        if (laserPrefab == null)
            yield break;

        float charge = laserChargeDuration * (phase == 3 ? 0.75f : 1f);

        for (float elapsed = 0f; elapsed < charge; elapsed += Time.deltaTime)
        {
            if (glare != null)
                glare.SetProgress(elapsed / charge);

            yield return null;
        }

        PlayerController player = FindPlayer();

        if (player == null)
        {
            HideGlare();
            yield break;
        }

        Vector3 target = player.transform.position;
        target.y = attackHeight;
        Vector3 direction = target - AttackOrigin;

        if (direction.sqrMagnitude < 0.0001f)
            direction = Vector3.forward;

        direction.Normalize();

        float fireDelay = 0f;
        for (int i = 0; i < count; i++)
        {
            float offset = count > 1 ? Mathf.Lerp(-spread * 0.5f, spread * 0.5f, i / (float)(count - 1)) : 0f;
            Vector3 laserDirection = Quaternion.Euler(0f, offset, 0f) * direction;

            EnemyLaser laser = Instantiate(laserPrefab);
            laser.Initialize(AttackOrigin + laserDirection * laserMuzzleDistance, laserDirection, health);
            fireDelay = laser.FireDelay;
        }

        if (glare != null)
            glare.SetProgress(1f);

        flare = Mathf.Max(flare, 0.6f);

        yield return Wait(fireDelay);

        HideGlare();
    }

    private IEnumerator RepeatedLaserFans(int times, int count, float spread)
    {
        for (int i = 0; i < times; i++)
        {
            yield return Wait(0.8f);
            yield return LaserFan(count, spread);
        }
    }

    private IEnumerator PlusLaser(int beamCount, float sweepAngle, float sweepDuration)
    {
        float startAngle = Random.value < 0.5f ? 0f : 180f / beamCount;
        float direction = Random.value < 0.5f ? 1f : -1f;

        CreatePlusBeams(beamCount);
        SetPlusBeams(startAngle, plusWarningWidth, 0.35f, false);

        if (orbit != null)
            orbit.Pulse();

        yield return Wait(plusWarningDuration * (phase == 3 ? 0.8f : 1f));

        for (float elapsed = 0f; elapsed < sweepDuration; elapsed += Time.deltaTime)
        {
            // Ease in and out so the sweep surges in the middle.
            float t = elapsed / sweepDuration;
            float eased = t * t * (3f - 2f * t);
            float angle = startAngle + direction * sweepAngle * eased;
            SetPlusBeams(angle, plusWidth, 1f, true);
            yield return null;
        }

        DestroyPlusBeams();
    }

    private void CreatePlusBeams(int count)
    {
        DestroyPlusBeams();

        for (int i = 0; i < count; i++)
        {
            GameObject beamObject = new GameObject("Boss Plus Beam");
            beamObject.transform.SetParent(transform, false);

            LineRenderer line = beamObject.AddComponent<LineRenderer>();
            line.useWorldSpace = true;
            line.positionCount = 2;
            line.textureMode = LineTextureMode.Stretch;
            line.alignment = LineAlignment.View;
            line.numCapVertices = 4;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            line.receiveShadows = false;

            if (plusBeamMaterial != null)
            {
                Material material = new Material(plusBeamMaterial);
                material.SetFloat("_Charge", 0f);
                line.material = material;
                plusMaterials.Add(material);
            }

            plusBeams.Add(line);
        }
    }

    private void SetPlusBeams(float angle, float width, float reveal, bool dealDamage)
    {
        Vector3 origin = AttackOrigin;
        bool hitPlayer = false;
        Health playerHealth = null;
        PlayerParry playerParry = null;
        float step = plusBeams.Count > 0 ? 360f / plusBeams.Count : 90f;

        for (int i = 0; i < plusBeams.Count; i++)
        {
            Vector3 direction = Quaternion.Euler(0f, angle + step * i, 0f) * Vector3.forward;
            float length = plusRange;

            if (Physics.Raycast(origin, direction, out RaycastHit wallHit, plusRange, plusWallLayers, QueryTriggerInteraction.Ignore))
                length = wallHit.distance;

            LineRenderer line = plusBeams[i];
            line.SetPosition(0, origin);
            line.SetPosition(1, origin + direction * length);
            line.startWidth = width;
            line.endWidth = width;

            if (i < plusMaterials.Count)
                plusMaterials[i].SetFloat("_BeamReveal", reveal);

            if (!dealDamage || hitPlayer)
                continue;

            if (Physics.SphereCast(origin, plusHitRadius, direction, out RaycastHit hit, length, plusHitLayers, QueryTriggerInteraction.Ignore))
            {
                playerHealth = hit.collider.GetComponentInParent<Health>();
                playerParry = hit.collider.GetComponentInParent<PlayerParry>();
                hitPlayer = playerHealth != null && playerHealth != health;
            }
        }

        if (!hitPlayer || Time.time < nextPlusDamageTime)
            return;

        if (playerParry != null && playerParry.IsParrying)
            return;

        nextPlusDamageTime = Time.time + plusDamageInterval;
        playerHealth.TakeDamage(plusDamage);
    }

    private void DestroyPlusBeams()
    {
        foreach (LineRenderer line in plusBeams)
        {
            if (line != null)
                Destroy(line.gameObject);
        }

        foreach (Material material in plusMaterials)
        {
            if (material != null)
                Destroy(material);
        }

        plusBeams.Clear();
        plusMaterials.Clear();
    }

    private IEnumerator Spiral(int arms, float duration, float turnSpeed, float interval)
    {
        if (bulletPrefab == null)
            yield break;

        float angle = Random.Range(0f, 360f);
        float nextShot = 0f;

        for (float elapsed = 0f; elapsed < duration; elapsed += Time.deltaTime)
        {
            angle += turnSpeed * Time.deltaTime;

            if (elapsed >= nextShot)
            {
                nextShot += interval;

                for (int arm = 0; arm < arms; arm++)
                    FireBullet(angle + 360f / arms * arm);
            }

            yield return null;
        }
    }

    private void FireBullet(float yaw)
    {
        if (bulletPrefab == null)
            return;

        Vector3 direction = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
        EnemyProjectile bullet = Instantiate(bulletPrefab, AttackOrigin, Quaternion.LookRotation(direction));
        bullet.Initialize(direction);
    }

    private void FireRing(int count, float offset)
    {
        for (int i = 0; i < count; i++)
            FireBullet(offset + 360f / count * i);
    }

    // ------------------------------------------------------------------ phase II / III attacks

    // Rings of force roll out from the core; each has a gap the player has to find (or dodge through).
    private IEnumerator ShockwaveVolley(int count, float gap, float interval)
    {
        PlayerController player = FindPlayer();
        float gapDirection = Random.Range(0f, 360f);

        for (int i = 0; i < count; i++)
        {
            // Telegraph: the core winds up.
            for (float t = 0f; t < 0.45f; t += Time.deltaTime)
            {
                pump = 0.2f * (t / 0.45f);
                if (glare != null)
                    glare.SetProgress(t / 0.45f);
                yield return null;
            }

            HideGlare();
            pump = 0.3f;
            flare = 1f;

            // Gap swings to the opposite side of where the player is standing, so they have to move.
            if (player != null)
            {
                Vector3 toPlayer = player.transform.position - transform.position;
                float playerYaw = Mathf.Atan2(toPlayer.x, toPlayer.z) * Mathf.Rad2Deg;
                gapDirection = playerYaw + Random.Range(110f, 250f);
            }
            else
            {
                gapDirection += 137f;
            }

            BossShockwave.Spawn(GroundPoint(transform.position), shockwaveRadius, shockwaveSpeed, shockwaveDamage, gap, gapDirection, health);

            if (orbit != null)
                orbit.Pulse();

            yield return Wait(interval);
        }
    }

    // Shards rain down around the player; the first one is aimed where they're heading.
    private IEnumerator MeteorRain(int count, float duration)
    {
        float gap = count > 1 ? duration / count : 0f;
        Vector3 lastPlayerPosition = Vector3.zero;
        bool hasLast = false;

        for (int i = 0; i < count; i++)
        {
            PlayerController player = FindPlayer();
            if (player == null)
                yield break;

            Vector3 playerPosition = player.transform.position;
            Vector3 velocity = hasLast && gap > 0f ? (playerPosition - lastPlayerPosition) / gap : Vector3.zero;
            velocity.y = 0f;
            lastPlayerPosition = playerPosition;
            hasLast = true;

            Vector3 target = i % 3 == 0
                ? playerPosition + Vector3.ClampMagnitude(velocity * meteorFallDelay, 5f)
                : playerPosition + RandomFlat(meteorScatter);

            if (TryGroundPoint(target, out Vector3 ground))
                BossMeteor.Spawn(ground, meteorRadius, meteorFallDelay, meteorDamage, health);

            yield return Wait(gap);
        }

        yield return Wait(meteorFallDelay);
    }

    // The orbiting shards break off and hunt the player. Parry one to send it back into the core.
    private IEnumerator SeekerVolley(int count)
    {
        if (orbit != null)
            orbit.Pulse();

        for (int i = 0; i < count; i++)
        {
            Vector3 origin;
            if (orbit != null && orbit.ShardCount > 0)
                origin = orbit.GetShardPosition(i % orbit.ShardCount);
            else
                origin = AttackOrigin + Quaternion.Euler(0f, 360f / count * i, 0f) * Vector3.forward * 2.5f;

            origin.y = attackHeight;
            Vector3 outward = origin - AttackOrigin;
            outward.y = 0f;
            if (outward.sqrMagnitude < 0.01f)
                outward = Vector3.forward;

            BossSeeker.Spawn(origin, outward.normalized, seekerSpeed * (phase == 3 ? 1.15f : 1f), seekerTurnRate, seekerLifetime, seekerDamage, health);
            flare = Mathf.Max(flare, 0.5f);

            yield return Wait(0.18f);
        }

        yield return Wait(1.2f);
    }

    // Phase III signature: the core inhales, then detonates in waves of bullets and a shockwave.
    private IEnumerator Nova()
    {
        if (cameraFollow != null)
            cameraFollow.Shake(novaChargeDuration, 0.06f);

        for (float t = 0f; t < novaChargeDuration; t += Time.deltaTime)
        {
            float p = t / novaChargeDuration;
            pump = 0.3f * p * p;
            spinBoost = Mathf.Max(spinBoost, 900f * p);
            if (glare != null)
                glare.SetProgress(p);
            if (cameraFollow != null)
                cameraFollow.SetZoom(0.12f * p);
            yield return null;
        }

        HideGlare();

        if (cameraFollow != null)
        {
            cameraFollow.SetZoom(0f);
            cameraFollow.Shake(0.5f, 0.45f);
            cameraFollow.PunchZoom(-0.12f, 0.4f);
        }

        DamageFeedback.FlashVignette(phaseThreeColor, 0.3f, 0.35f);
        flare = 1f;
        pump = 0.4f;

        if (orbit != null)
            orbit.Pulse();

        BossShockwave.Spawn(GroundPoint(transform.position), shockwaveRadius, shockwaveSpeed * 1.2f, shockwaveDamage, shockwaveGap, Random.Range(0f, 360f), health);

        float offset = Random.Range(0f, 360f);
        for (int wave = 0; wave < novaWaves; wave++)
        {
            FireRing(novaBullets, offset + wave * (180f / novaBullets));
            yield return Wait(0.3f);
        }

        yield return Wait(0.8f);
    }

    // ------------------------------------------------------------------ helpers

    private static Vector3 RandomFlat(float radius)
    {
        Vector2 offset = Random.insideUnitCircle * radius;
        return new Vector3(offset.x, 0f, offset.y);
    }

    private bool TryGroundPoint(Vector3 position, out Vector3 ground)
    {
        Vector3 from = new Vector3(position.x, position.y + 10f, position.z);
        if (Physics.Raycast(from, Vector3.down, out RaycastHit hit, 30f, groundLayers, QueryTriggerInteraction.Ignore) && hit.normal.y > 0.6f)
        {
            ground = hit.point;
            return true;
        }

        ground = position;
        return false;
    }

    private Vector3 GroundPoint(Vector3 position)
    {
        PlayerController player = FindPlayer();
        float y = player != null ? player.transform.position.y : 0f;
        return new Vector3(position.x, y, position.z);
    }

    private void HealPlayer()
    {
        if (healPerHit <= 0)
            return;

        PlayerController player = FindPlayer();
        if (player == null)
            return;

        Health playerHealth = player.GetComponent<Health>();
        if (playerHealth != null)
            playerHealth.Heal(healPerHit);
    }

    private void HideGlare()
    {
        if (glare != null)
            glare.Hide();
    }

    // ------------------------------------------------------------------ death

    private void Die()
    {
        dead = true;

        StopAllCoroutines();
        CleanupAttacks();

        if (health != null)
            health.Invincible = false;

        if (hurtbox != null)
            hurtbox.enabled = false;

        if (exitGate != null)
            exitGate.Open();

        if (orbit != null)
            orbit.Burst();

        if (cameraFollow != null)
        {
            cameraFollow.Shake(1f, 0.7f);
            cameraFollow.PunchZoom(-0.2f, 0.8f);
        }

        DamageFeedback.FlashVignette(Color.white, 0.6f, 0.6f);
        BossShockwave.Spawn(GroundPoint(transform.position), shockwaveRadius * 1.3f, shockwaveSpeed * 2f, 0, 0f, 0f, health);

        Explode();
        StartCoroutine(DeathSlowMotion());
        StartCoroutine(FadeOutMusic());
    }

    private IEnumerator FadeOutMusic()
    {
        List<AudioSource> sources = new List<AudioSource>();
        List<float> startVolumes = new List<float>();
        foreach (GameObject bgm in GameObject.FindGameObjectsWithTag("bgm"))
        {
            AudioSource source = bgm.GetComponent<AudioSource>();
            if (source == null)
                continue;

            sources.Add(source);
            startVolumes.Add(source.volume);
        }

        for (float t = 0f; t < musicFadeDuration; )
        {
            if (!PauseMenu.IsPaused)
                t += Time.unscaledDeltaTime;

            float k = Mathf.Clamp01(1f - t / musicFadeDuration);
            for (int i = 0; i < sources.Count; i++)
            {
                if (sources[i] != null)
                    sources[i].volume = startVolumes[i] * k;
            }
            yield return null;
        }

        foreach (AudioSource source in sources)
        {
            if (source != null)
                source.Stop();
        }
    }

    private IEnumerator DeathSlowMotion()
    {
        if (Time.timeScale < 0.99f)
            yield break;

        Time.timeScale = 0.25f;
        yield return new WaitForSecondsRealtime(1.1f);

        while (PauseMenu.IsPaused)
            yield return null;

        Time.timeScale = 1f;
    }

    private void Explode()
    {
        if (bodyLight != null)
            bodyLight.enabled = false;

        if (bodyMesh == null || bodyMesh.sharedMesh == null)
            return;

        MeshRenderer bodyRenderer = bodyMesh.GetComponent<MeshRenderer>();
        Material[] materials = bodyRenderer != null ? bodyRenderer.sharedMaterials : new Material[0];
        Transform body = bodyMesh.transform;
        Vector3 center = body.position;
        Vector3[] vertices = bodyMesh.sharedMesh.vertices;
        int[] triangles = bodyMesh.sharedMesh.triangles;

        if (bodyRenderer != null)
            bodyRenderer.enabled = false;

        Collider[] playerColliders = new Collider[0];
        PlayerController player = FindPlayer();
        if (player != null)
            playerColliders = player.GetComponentsInChildren<Collider>();

        List<Transform> shards = new List<Transform>();

        for (int i = 0; i + 2 < triangles.Length; i += 3)
        {
            Vector3 a = body.TransformPoint(vertices[triangles[i]]);
            Vector3 b = body.TransformPoint(vertices[triangles[i + 1]]);
            Vector3 c = body.TransformPoint(vertices[triangles[i + 2]]);
            Vector3 ab = (a + b) * 0.5f;
            Vector3 bc = (b + c) * 0.5f;
            Vector3 ca = (c + a) * 0.5f;

            shards.Add(CreateShard(a, ab, ca, center, materials, playerColliders));
            shards.Add(CreateShard(ab, b, bc, center, materials, playerColliders));
            shards.Add(CreateShard(ca, bc, c, center, materials, playerColliders));
            shards.Add(CreateShard(ab, bc, ca, center, materials, playerColliders));
        }

        StartCoroutine(ShrinkShards(shards));
    }

    private Transform CreateShard(Vector3 a, Vector3 b, Vector3 c, Vector3 center, Material[] materials, Collider[] playerColliders)
    {
        Vector3 middle = (a + b + c) / 3f;
        Vector3 normal = Vector3.Cross(b - a, c - a).normalized;
        Vector3 back = -normal * ShardThickness;

        Vector3 la = a - middle;
        Vector3 lb = b - middle;
        Vector3 lc = c - middle;

        Mesh mesh = new Mesh();
        mesh.name = "Boss Shard";
        mesh.vertices = new[] { la, lb, lc, la + back, lc + back, lb + back, la, lb, lb + back, la + back, lb, lc, lc + back, lb + back, lc, la, la + back, lc + back };
        mesh.triangles = new[] { 0, 1, 2, 3, 4, 5, 6, 8, 7, 6, 9, 8, 10, 12, 11, 10, 13, 12, 14, 16, 15, 14, 17, 16 };
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();

        GameObject shard = new GameObject("Boss Shard");
        shard.layer = 2;
        shard.transform.position = middle;
        shard.AddComponent<MeshFilter>().sharedMesh = mesh;
        shard.AddComponent<MeshRenderer>().sharedMaterials = materials;

        MeshCollider shardCollider = shard.AddComponent<MeshCollider>();
        shardCollider.sharedMesh = mesh;
        shardCollider.convex = true;

        foreach (Collider playerCollider in playerColliders)
        {
            if (playerCollider != null)
                Physics.IgnoreCollision(shardCollider, playerCollider);
        }

        Rigidbody body = shard.AddComponent<Rigidbody>();
        body.mass = 0.2f;
        Vector3 outward = middle - center;
        outward = outward.sqrMagnitude > 0.0001f ? outward.normalized : Random.onUnitSphere;
        body.linearVelocity = outward * ShardSpeed * Random.Range(0.7f, 1.3f) + Vector3.up * ShardUpSpeed;
        body.angularVelocity = Random.onUnitSphere * ShardSpin;

        return shard.transform;
    }

    private IEnumerator ShrinkShards(List<Transform> shards)
    {
        yield return Wait(Mathf.Max(0f, ShardLifetime - ShardShrinkDuration));

        for (float elapsed = 0f; elapsed < ShardShrinkDuration; elapsed += Time.deltaTime)
        {
            float scale = 1f - elapsed / ShardShrinkDuration;

            foreach (Transform shard in shards)
            {
                if (shard != null)
                    shard.localScale = Vector3.one * scale;
            }

            yield return null;
        }

        foreach (Transform shard in shards)
        {
            if (shard == null)
                continue;

            MeshFilter filter = shard.GetComponent<MeshFilter>();
            if (filter != null && filter.sharedMesh != null)
                Destroy(filter.sharedMesh);

            Destroy(shard.gameObject);
        }
    }
}

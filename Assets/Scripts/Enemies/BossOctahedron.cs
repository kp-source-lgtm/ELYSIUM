using System.Collections;
using System.Collections.Generic;
using UnityEngine;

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

    private EnemyAttackGlare glare;
    private readonly List<LineRenderer> plusBeams = new List<LineRenderer>();
    private readonly List<Material> plusMaterials = new List<Material>();
    private float nextPlusDamageTime;
    private int lastHealth = -1;

    private Vector3 AttackOrigin => new Vector3(transform.position.x, attackHeight, transform.position.z);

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

        StartCoroutine(RunSequence());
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

    private IEnumerator RunSequence()
    {
        yield return Wait(startDelay);

        while (true)
        {
            yield return WithRandomLasers(PlusLaser());
            yield return Wait(pauseBetweenAttacks);
            yield return StandardLasers();
            yield return Wait(pauseBetweenAttacks);
            yield return WithRandomLasers(Spiral());
            yield return Wait(pauseBetweenAttacks);
            yield return StandardLasers();
            yield return Wait(pauseBetweenAttacks);
        }
    }

    private IEnumerator WithRandomLasers(IEnumerator attack)
    {
        Coroutine lasers = StartCoroutine(RandomLasers());

        yield return attack;

        StopCoroutine(lasers);
        HideGlare();
    }

    private IEnumerator RandomLasers()
    {
        while (true)
        {
            yield return Wait(Random.Range(MinOverlapLaserDelay, MaxOverlapLaserDelay));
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
        if (laserPrefab == null)
            yield break;

        for (float elapsed = 0f; elapsed < laserChargeDuration; elapsed += Time.deltaTime)
        {
            if (glare != null)
                glare.SetProgress(elapsed / laserChargeDuration);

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

        EnemyLaser laser = Instantiate(laserPrefab);
        laser.Initialize(AttackOrigin + direction * laserMuzzleDistance, direction, health);

        if (glare != null)
            glare.SetProgress(1f);

        yield return Wait(laser.FireDelay);

        HideGlare();
    }

    private IEnumerator PlusLaser()
    {
        float startAngle = Random.value < 0.5f ? 0f : 45f;

        CreatePlusBeams();
        SetPlusBeams(startAngle, plusWarningWidth, 0.35f, false);

        yield return Wait(plusWarningDuration);

        for (float elapsed = 0f; elapsed < plusSweepDuration; elapsed += Time.deltaTime)
        {
            float angle = startAngle + plusSweepAngle * (elapsed / plusSweepDuration);
            SetPlusBeams(angle, plusWidth, 1f, true);
            yield return null;
        }

        DestroyPlusBeams();
    }

    private void CreatePlusBeams()
    {
        DestroyPlusBeams();

        for (int i = 0; i < 4; i++)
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

        for (int i = 0; i < plusBeams.Count; i++)
        {
            Vector3 direction = Quaternion.Euler(0f, angle + 90f * i, 0f) * Vector3.forward;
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

    private IEnumerator Spiral()
    {
        if (bulletPrefab == null)
            yield break;

        float angle = Random.Range(0f, 360f);
        float nextShot = 0f;

        for (float elapsed = 0f; elapsed < spiralDuration; elapsed += Time.deltaTime)
        {
            angle += spiralTurnSpeed * Time.deltaTime;

            if (elapsed >= nextShot)
            {
                nextShot += spiralFireInterval;

                for (int arm = 0; arm < spiralArms; arm++)
                {
                    Vector3 direction = Quaternion.Euler(0f, angle + 360f / spiralArms * arm, 0f) * Vector3.forward;
                    EnemyProjectile bullet = Instantiate(bulletPrefab, AttackOrigin, Quaternion.LookRotation(direction));
                    bullet.Initialize(direction);
                }
            }

            yield return null;
        }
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

    private void OnHealthChanged(int current, int maximum)
    {
        if (lastHealth >= 0 && current < lastHealth)
            HealPlayer();

        lastHealth = current;

        if (current > 0)
            return;

        StopAllCoroutines();
        DestroyPlusBeams();
        HideGlare();

        if (hurtbox != null)
            hurtbox.enabled = false;

        if (exitGate != null)
            exitGate.Open();

        Explode();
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

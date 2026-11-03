using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class SuperLaser : MonoBehaviour
{
    [Header("Beam")]
    [SerializeField] private float maxRange = 28f;
    [SerializeField] private float beamDuration = 0.1f;
    [SerializeField] private float snapDuration = 0.1f;
    [SerializeField] private float beamWidth = 1.05f;
    [SerializeField] private float capBackReach = 0.8f;
    [SerializeField] private Color beamColor = new Color(1f, 0.82f, 0.2f, 1f);

    [Header("Charge")]
    [SerializeField] private float chargeDuration = 0.3f;

    [Header("Sound")]
    [SerializeField] private AudioClip laserSound;
    [SerializeField] private float laserSoundVolume = 0.6f;
    [SerializeField] private float laserSoundBlastTime = 1.57f;

    [Header("Camera")]
    [SerializeField] private float chargeZoom = 0.12f;
    [SerializeField] private float fireShakeDuration = 0.3f;
    [SerializeField] private float fireShakeStrength = 0.35f;
    [SerializeField] private float fireKickZoom = -0.1f;
    [SerializeField] private float fireKickDuration = 0.35f;

    [Header("Damage")]
    [SerializeField] private int damage = 200;
    [SerializeField] private float killForce = 25f;
    [SerializeField] private float hitRadius = 1.05f;
    [SerializeField] private LayerMask hitLayers;

    [Header("Death")]
    [SerializeField] private GameObject burnEffectPrefab;

    [Header("Shader")]
    [SerializeField] private Material beamMaterialTemplate;

    private LineRenderer lineRenderer;
    private Material beamMaterial;
    private Supercharge source;
    private FixedCameraFollow cameraFollow;
    private Vector3 beamOrigin;
    private Vector3 beamDirection = Vector3.forward;

    public float ChargeDuration => chargeDuration;
    public float TotalDuration => chargeDuration + beamDuration + snapDuration;

    // shared with SuperOrb so both supers use the same sound and burn effect
    public AudioClip LaserSound => laserSound;
    public float LaserSoundBlastTime => laserSoundBlastTime;
    public float LaserSoundVolume => laserSoundVolume;
    public GameObject BurnEffectPrefab => burnEffectPrefab;

    private void Awake()
    {
        if (hitLayers.value == 0)
            hitLayers = LayerMask.GetMask("Default", "Enemy", "Environment");
    }

    public void Initialize(Supercharge source, Health ignoredHealth)
    {
        this.source = source;
        cameraFollow = FindFirstObjectByType<FixedCameraFollow>();
        BuildBeam();
        PlayLaserSound();
        StartCoroutine(ChargeThenFire(ignoredHealth));
    }

    private void PlayLaserSound()
    {
        if (laserSound == null)
            return;

        GameObject soundObject = new GameObject("SuperLaserSound");
        AudioSource audioSource = soundObject.AddComponent<AudioSource>();
        audioSource.clip = laserSound;
        audioSource.volume = laserSoundVolume;

        float startTime = Mathf.Clamp(laserSoundBlastTime - chargeDuration, 0f, Mathf.Max(laserSound.length - 0.05f, 0f));
        audioSource.time = startTime;
        audioSource.Play();
        Destroy(soundObject, laserSound.length - startTime);
    }

    private IEnumerator ChargeThenFire(Health ignoredHealth)
    {
        float elapsed = 0f;
        while (elapsed < chargeDuration)
        {
            AimBeam();
            elapsed += Time.deltaTime;
            float charge = chargeDuration > 0f
                ? Mathf.Clamp01(elapsed / chargeDuration)
                : 1f;

            if (beamMaterial != null && beamMaterial.HasProperty("_Charge"))
                beamMaterial.SetFloat("_Charge", charge);

            if (cameraFollow != null)
                cameraFollow.SetZoom(chargeZoom * charge);

            yield return null;
        }

        AimBeam();

        if (cameraFollow != null)
        {
            cameraFollow.SetZoom(0f);
            cameraFollow.Shake(fireShakeDuration, fireShakeStrength);
            cameraFollow.PunchZoom(fireKickZoom, fireKickDuration);
        }

        if (source != null)
            source.OnLaserFired(beamDirection);

        if (beamMaterial != null)
        {
            if (beamMaterial.HasProperty("_Charge"))
                beamMaterial.SetFloat("_Charge", 0f);
            if (beamMaterial.HasProperty("_BeamReveal"))
                beamMaterial.SetFloat("_BeamReveal", 1f);
        }

        ApplyHits(beamOrigin, beamDirection, ignoredHealth);

        yield return FadeAndDestroy();
    }

    private void OnDestroy()
    {
        if (cameraFollow != null)
            cameraFollow.SetZoom(0f);
    }

    private void AimBeam()
    {
        if (source != null)
            source.GetAim(out beamOrigin, out beamDirection);

        Vector3 endPoint = beamOrigin + beamDirection * maxRange;
        float visualOffset = Mathf.Min(
            Mathf.Max(beamWidth * 0.5f - capBackReach, 0f),
            maxRange
        );
        SetBeamPositions(beamOrigin + beamDirection * visualOffset, endPoint);
    }

    private void ApplyHits(
        Vector3 origin,
        Vector3 direction,
        Health ignoredHealth)
    {
        HashSet<Health> damagedTargets = new HashSet<Health>();

        Collider[] overlapping = Physics.OverlapSphere(
            origin,
            hitRadius,
            hitLayers,
            QueryTriggerInteraction.Ignore
        );

        foreach (Collider overlap in overlapping)
            TryDamage(overlap, ignoredHealth, damagedTargets);

        RaycastHit[] hits = Physics.SphereCastAll(
            origin,
            hitRadius,
            direction,
            maxRange,
            hitLayers,
            QueryTriggerInteraction.Ignore
        );

        foreach (RaycastHit hit in hits)
            TryDamage(hit.collider, ignoredHealth, damagedTargets);
    }

    private void TryDamage(
        Collider hitCollider,
        Health ignoredHealth,
        HashSet<Health> damagedTargets)
    {
        if (hitCollider == null)
            return;

        Health health = hitCollider.GetComponentInParent<Health>();
        if (health == null || health == ignoredHealth)
            return;

        if (damagedTargets.Add(health))
        {
            health.TakeDamage(damage, beamDirection * killForce);

            if (health.IsDead)
            {
                Blacken(health.gameObject);
                Ignite(health.gameObject);
            }
        }
    }

    private void Ignite(GameObject target)
    {
        Ignite(target, burnEffectPrefab);
    }

    public static void Ignite(GameObject target, GameObject burnEffectPrefab)
    {
        if (burnEffectPrefab == null)
            return;

        bool lit = false;
        foreach (Rigidbody body in target.GetComponentsInChildren<Rigidbody>())
        {
            if (body.transform == target.transform || body.isKinematic)
                continue;

            Instantiate(burnEffectPrefab, body.worldCenterOfMass, burnEffectPrefab.transform.rotation, body.transform);
            lit = true;
        }

        if (!lit)
            Instantiate(burnEffectPrefab, target.transform.position, burnEffectPrefab.transform.rotation, target.transform);
    }

    public static void Blacken(GameObject target)
    {
        MaterialPropertyBlock block = new MaterialPropertyBlock();

        foreach (Renderer renderer in target.GetComponentsInChildren<Renderer>())
        {
            if (!(renderer is MeshRenderer) && !(renderer is SkinnedMeshRenderer))
                continue;

            renderer.GetPropertyBlock(block);
            block.SetColor("_BaseColor", Color.black);
            block.SetColor("_Color", Color.black);
            block.SetColor("_EmissionColor", Color.black);
            renderer.SetPropertyBlock(block);
        }
    }

    private void BuildBeam()
    {
        lineRenderer = gameObject.AddComponent<LineRenderer>();
        lineRenderer.useWorldSpace = true;
        lineRenderer.positionCount = 25;
        lineRenderer.textureMode = LineTextureMode.Stretch;

        lineRenderer.startWidth = beamWidth;
        lineRenderer.endWidth = beamWidth * 0.55f;
        lineRenderer.numCapVertices = 4;
        lineRenderer.numCornerVertices = 2;
        lineRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        lineRenderer.receiveShadows = false;
        lineRenderer.alignment = LineAlignment.View;

        beamMaterial = CreateBeamMaterial();

        if (beamMaterial != null)
        {
            if (beamMaterial.HasProperty("_BeamReveal"))
                beamMaterial.SetFloat("_BeamReveal", 0f);
            if (beamMaterial.HasProperty("_Charge"))
                beamMaterial.SetFloat("_Charge", 0f);

            lineRenderer.material = beamMaterial;
        }
        lineRenderer.startColor = beamColor;
        lineRenderer.endColor = beamColor;
    }

    private void SetBeamPositions(Vector3 origin, Vector3 endPoint)
    {
        int segments = lineRenderer.positionCount - 1;
        for (int i = 0; i <= segments; i++)
        {
            float t = i / (float)segments;
            lineRenderer.SetPosition(i, Vector3.Lerp(origin, endPoint, t));
        }

        if (beamMaterial == null)
            return;

        Vector3 beamAxis = endPoint - origin;
        beamAxis = beamAxis.sqrMagnitude > 0.0001f
            ? beamAxis.normalized
            : Vector3.forward;

        if (beamMaterial.HasProperty("_BeamOrigin"))
            beamMaterial.SetVector("_BeamOrigin", origin);
        if (beamMaterial.HasProperty("_BeamAxis"))
            beamMaterial.SetVector("_BeamAxis", beamAxis);
    }

    private IEnumerator FadeAndDestroy()
    {
        if (beamDuration > 0f)
            yield return new WaitForSeconds(beamDuration);

        float elapsed = 0f;
        float startWidth = beamWidth;
        float snapTime = Mathf.Max(snapDuration, 0.01f);

        while (elapsed < snapTime)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / snapTime);
            float fade = 1f - t * t * t;

            if (lineRenderer != null)
            {
                lineRenderer.startWidth = startWidth * fade;
                lineRenderer.endWidth = startWidth * 0.55f * fade;
            }

            if (beamMaterial != null && beamMaterial.HasProperty("_BeamReveal"))
                beamMaterial.SetFloat("_BeamReveal", fade);

            yield return null;
        }

        if (beamMaterial != null)
            Destroy(beamMaterial);

        Destroy(gameObject);
    }

    private Material CreateBeamMaterial()
    {
        if (beamMaterialTemplate != null)
            return new Material(beamMaterialTemplate);

        Shader shader = ResolveBeamShader();
        return shader != null ? new Material(shader) : null;
    }

    private static Shader ResolveBeamShader()
    {
        Shader shader = Shader.Find("LateBloomers/BloomBeam");

        if (shader == null)
            shader = Shader.Find("Unlit/Color");

        if (shader == null)
            shader = Shader.Find("Standard");

        return shader;
    }
}

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class SuperLaser : MonoBehaviour
{
    [Header("Beam")]
    [SerializeField] private float maxRange = 28f;
    [SerializeField] private float beamDuration = 0.1f;
    [SerializeField] private float snapDuration = 0.1f;
    [SerializeField] private float beamWidth = 0.35f;
    [SerializeField] private Color beamColor = new Color(1f, 0.82f, 0.2f, 1f);

    [Header("Charge")]
    [SerializeField] private float chargeDuration = 0.5f;

    [Header("Damage")]
    [SerializeField] private int damage = 100;
    [SerializeField] private float hitRadius = 0.35f;
    [SerializeField] private LayerMask hitLayers;

    [Header("Shader")]
    [SerializeField] private Material beamMaterialTemplate;

    private LineRenderer lineRenderer;
    private Material beamMaterial;

    private void Awake()
    {
        if (hitLayers.value == 0)
            hitLayers = LayerMask.GetMask("Default", "Enemy", "Environment");
    }

    public void Initialize(Vector3 origin, Vector3 direction, Health ignoredHealth)
    {
        if (direction.sqrMagnitude < 0.01f)
            direction = Vector3.forward;
        else
            direction.Normalize();

        Vector3 endPoint = origin + direction * maxRange;
        ApplyHits(origin, direction, ignoredHealth, ref endPoint, false);
        BuildBeam(origin, endPoint);
        StartCoroutine(ChargeThenFire(origin, direction, endPoint, ignoredHealth));
    }

    private IEnumerator ChargeThenFire(
        Vector3 origin,
        Vector3 direction,
        Vector3 endPoint,
        Health ignoredHealth)
    {
        float elapsed = 0f;
        while (elapsed < chargeDuration)
        {
            elapsed += Time.deltaTime;
            float charge = chargeDuration > 0f
                ? Mathf.Clamp01(elapsed / chargeDuration)
                : 1f;

            if (beamMaterial != null && beamMaterial.HasProperty("_Charge"))
                beamMaterial.SetFloat("_Charge", charge);

            yield return null;
        }

        if (beamMaterial != null)
        {
            if (beamMaterial.HasProperty("_Charge"))
                beamMaterial.SetFloat("_Charge", 0f);
            if (beamMaterial.HasProperty("_BeamReveal"))
                beamMaterial.SetFloat("_BeamReveal", 1f);
        }

        Vector3 damageEnd = endPoint;
        ApplyHits(origin, direction, ignoredHealth, ref damageEnd, true);

        yield return FadeAndDestroy();
    }

    private void ApplyHits(
        Vector3 origin,
        Vector3 direction,
        Health ignoredHealth,
        ref Vector3 endPoint,
        bool applyDamage)
    {
        HashSet<Health> damagedTargets = new HashSet<Health>();

        Collider[] overlapping = Physics.OverlapSphere(
            origin,
            hitRadius,
            hitLayers,
            QueryTriggerInteraction.Ignore
        );

        foreach (Collider overlap in overlapping)
            TryDamage(overlap, ignoredHealth, damagedTargets, applyDamage);

        RaycastHit[] hits = Physics.SphereCastAll(
            origin,
            hitRadius,
            direction,
            maxRange,
            hitLayers,
            QueryTriggerInteraction.Ignore
        );

        System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

        foreach (RaycastHit hit in hits)
        {
            if (hit.collider == null)
                continue;

            if (TryDamage(hit.collider, ignoredHealth, damagedTargets, applyDamage))
                continue;

            endPoint = origin + direction * Mathf.Max(hit.distance, 0.1f);
            return;
        }
    }

    private bool TryDamage(
        Collider hitCollider,
        Health ignoredHealth,
        HashSet<Health> damagedTargets,
        bool applyDamage)
    {
        if (hitCollider == null)
            return false;

        Health health = hitCollider.GetComponentInParent<Health>();
        if (health == null || health == ignoredHealth)
            return health == ignoredHealth;

        if (damagedTargets.Add(health) && applyDamage)
            health.TakeDamage(damage);

        return true;
    }

    private void BuildBeam(Vector3 origin, Vector3 endPoint)
    {
        lineRenderer = gameObject.AddComponent<LineRenderer>();
        lineRenderer.positionCount = 2;
        lineRenderer.useWorldSpace = true;

        int segments = 24;
        lineRenderer.positionCount = segments + 1;
        lineRenderer.textureMode = LineTextureMode.Stretch;
        for (int i = 0; i <= segments; i++)
        {
            float t = i / (float)segments;
            lineRenderer.SetPosition(i, Vector3.Lerp(origin, endPoint, t));
        }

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

            // useWorldSpace writes world positions into the mesh and this object is never
            // moved off the origin, so the shader's object space matches these coordinates
            Vector3 beamAxis = endPoint - origin;
            beamAxis = beamAxis.sqrMagnitude > 0.0001f
                ? beamAxis.normalized
                : Vector3.forward;

            if (beamMaterial.HasProperty("_BeamOrigin"))
                beamMaterial.SetVector("_BeamOrigin", origin);
            if (beamMaterial.HasProperty("_BeamAxis"))
                beamMaterial.SetVector("_BeamAxis", beamAxis);

            lineRenderer.material = beamMaterial;
        }
        lineRenderer.startColor = beamColor;
        lineRenderer.endColor = beamColor;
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
